using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PosCloud.Application.Common.Exceptions;
using PosCloud.Application.Common.Interfaces;
using PosCloud.Application.Features.Telegram.Dtos;
using PosCloud.Domain.Entities;

namespace PosCloud.Application.Features.Telegram;

public interface ITelegramStoreService
{
    Task<TelegramStoreSettingsDto> GetMineAsync(CancellationToken ct = default);
    Task<TelegramStoreSettingsDto> UpdateMineAsync(UpdateTelegramStoreRequest request, CancellationToken ct = default);

    /// <summary>Botga oxirgi yozgan chatlar — admin qaysi biriga buyurtma xabari kelishini tanlaydi.</summary>
    Task<IReadOnlyList<TelegramChatCandidateDto>> GetChatCandidatesAsync(CancellationToken ct = default);

    /// <summary>Ulangan chatlarga sinov xabari.</summary>
    Task<TelegramTestResultDto> SendTestAsync(CancellationToken ct = default);

    /// <summary>Mini App havolasi: {MiniAppUrl}?store={slug}. Sozlanmagan bo'lsa null.</summary>
    string? BuildMiniAppUrl(string? slug);

    /// <summary>Kanal yoki guruhga "Do'konni ochish" tugmali post (bot u yerda admin bo'lishi kerak).</summary>
    Task SendChannelPostAsync(TelegramChannelPostRequest request, CancellationToken ct = default);
}

/// <summary>
/// Do'kon admini o'z Telegram botini ulaydi: token (BotFather), buyurtma xabarlari keladigan chatlar,
/// Mini App'dagi logo, rasmlar va tavsif. Token saqlanganda bot menyusiga "Do'kon" tugmasi o'rnatiladi.
/// </summary>
public class TelegramStoreService : ITelegramStoreService
{
    private static readonly Regex TokenRegex = new(@"^\d{5,15}:[A-Za-z0-9_-]{30,60}$", RegexOptions.Compiled);
    private static readonly Regex ChatIdRegex = new(@"^(-?\d{3,20}|@[A-Za-z0-9_]{5,32})$", RegexOptions.Compiled);
    private static readonly Regex ColorRegex = new("^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);
    private static readonly Regex UsernameRegex = new("^[A-Za-z0-9_]{5,32}$", RegexOptions.Compiled);

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly ITelegramBotApi _bot;
    private readonly ITelegramConfig _config;
    private readonly ITelegramChatRegistry _chatRegistry;

    public TelegramStoreService(IApplicationDbContext db, ICurrentUser currentUser, ITelegramBotApi bot, ITelegramConfig config,
        ITelegramChatRegistry chatRegistry)
    {
        _db = db;
        _currentUser = currentUser;
        _bot = bot;
        _config = config;
        _chatRegistry = chatRegistry;
    }

    public async Task<TelegramStoreSettingsDto> GetMineAsync(CancellationToken ct = default)
    {
        var (org, settings) = await LoadAsync(ct);
        return ToDto(org, settings);
    }

    public async Task<TelegramStoreSettingsDto> UpdateMineAsync(UpdateTelegramStoreRequest r, CancellationToken ct = default)
    {
        var (org, settings) = await LoadAsync(ct);
        if (settings is null || !settings.TelegramMiniAppEnabled)
            throw new ValidationException("Telegram Mini App bu tashkilot uchun yoqilmagan. Administrator bilan bog'laning.");

        // --- Bot tokeni ---
        if (r.BotToken is not null)
        {
            var token = r.BotToken.Trim();
            if (token.Length == 0)
            {
                settings.TelegramBotToken = null;
                settings.TelegramBotUsername = null;
            }
            else if (token != settings.TelegramBotToken)
            {
                if (!TokenRegex.IsMatch(token))
                    throw new ValidationException("Bot tokeni noto'g'ri. @BotFather bergan tokenni to'liq nusxalang (123456:ABC...).");
                if (await _db.OnlineStoreSettings.IgnoreQueryFilters()
                        .AnyAsync(s => s.TelegramBotToken == token && s.OrganizationId != org.Id, ct))
                    throw new ConflictException("Bu bot boshqa do'konga ulangan.");

                var me = await _bot.GetMeAsync(token, ct)
                         ?? throw new ValidationException("Bot topilmadi: token noto'g'ri yoki bekor qilingan.");
                settings.TelegramBotToken = token;
                settings.TelegramBotUsername = me.Username;
            }
        }

        // --- Buyurtma xabarlari chatlari ---
        var chatIds = r.NotifyChatIds.Select(c => c.Trim()).Where(c => c.Length > 0).Distinct().ToList();
        var bad = chatIds.FirstOrDefault(c => !ChatIdRegex.IsMatch(c));
        if (bad is not null) throw new ValidationException($"Chat ID noto'g'ri: {bad}");
        settings.TelegramNotifyChatIds = chatIds.Count == 0 ? null : string.Join(',', chatIds);

        // --- Ko'rinish ---
        settings.DisplayName = NullIfEmpty(r.DisplayName);
        settings.Description = NullIfEmpty(r.Description);
        settings.LogoUrl = NullIfEmpty(r.LogoUrl);
        var color = NullIfEmpty(r.BrandColor)?.ToUpperInvariant();
        if (color is not null && !ColorRegex.IsMatch(color))
            throw new ValidationException("Rang #RRGGBB ko'rinishida bo'lishi kerak.");
        if (color is not null) settings.BrandColor = color;

        var covers = r.CoverImageUrls.Select(u => u.Trim()).Where(u => u.Length > 0).Distinct().Take(10).ToList();
        if (covers.Any(u => u.Length > 500 || u.Contains('\n')))
            throw new ValidationException("Rasm manzili noto'g'ri.");
        settings.CoverImageUrls = covers.Count == 0 ? null : string.Join('\n', covers);

        settings.SupportPhone = NullIfEmpty(r.SupportPhone);
        var support = NullIfEmpty(r.SupportTelegram)?.TrimStart('@');
        if (support is not null && !UsernameRegex.IsMatch(support))
            throw new ValidationException("Telegram username 5–32 ta lotin harfi, raqam yoki '_' bo'lishi kerak.");
        settings.SupportTelegram = support;

        await _db.SaveChangesAsync(ct);

        // Bot menyusidagi tugma — mijoz botni ochganda "Do'kon" tugmasi bilan Mini App ochiladi.
        if (settings.TelegramBotToken is { } botToken && BuildMiniAppUrl(settings.Slug) is { } url)
            await _bot.SetMenuButtonAsync(botToken, "🛍 Do'kon", url, ct);

        return ToDto(org, settings);
    }

    public async Task<IReadOnlyList<TelegramChatCandidateDto>> GetChatCandidatesAsync(CancellationToken ct = default)
    {
        var (_, settings) = await LoadAsync(ct);
        if (settings?.TelegramBotToken is not { } token)
            throw new ValidationException("Avval bot tokenini saqlang.");

        var connected = SplitChatIds(settings.TelegramNotifyChatIds).ToHashSet();
        // Polling xizmati yangilanishlarni o'qib bo'lgan bo'ladi — u ko'rgan chatlar + hali o'qilmaganlari.
        var chats = _chatRegistry.Get(token)
            .Concat(await _bot.GetRecentChatsAsync(token, ct))
            .GroupBy(c => c.Id).Select(g => g.Last()).ToList();
        return chats.Select(c => new TelegramChatCandidateDto
        {
            Id = c.Id.ToString(),
            Title = string.IsNullOrWhiteSpace(c.Title) ? c.Id.ToString() : c.Title,
            Type = c.Type,
            IsConnected = connected.Contains(c.Id.ToString())
        }).ToList();
    }

    public async Task<TelegramTestResultDto> SendTestAsync(CancellationToken ct = default)
    {
        var (org, settings) = await LoadAsync(ct);
        if (settings?.TelegramBotToken is not { } token)
            throw new ValidationException("Avval bot tokenini saqlang.");
        var chatIds = SplitChatIds(settings.TelegramNotifyChatIds).ToList();
        if (chatIds.Count == 0)
            throw new ValidationException("Buyurtma xabarlari uchun kamida bitta chat ulang.");

        var name = TelegramText.Escape(settings.DisplayName ?? org.Name);
        var result = new TelegramTestResultDto();
        foreach (var chatId in chatIds)
        {
            var ok = await _bot.SendMessageAsync(token, chatId,
                $"✅ <b>{name}</b>\nSinov xabari: yangi buyurtmalar shu chatga keladi.", null, ct);
            if (ok) result.Sent++; else result.Failed++;
        }
        return result;
    }

    public async Task SendChannelPostAsync(TelegramChannelPostRequest r, CancellationToken ct = default)
    {
        var (org, settings) = await LoadAsync(ct);
        if (settings is null || !settings.TelegramMiniAppEnabled)
            throw new ValidationException("Telegram Mini App bu tashkilot uchun yoqilmagan.");
        if (settings.TelegramBotToken is not { } token || settings.TelegramBotUsername is not { Length: > 0 } username)
            throw new ValidationException("Avval bot tokenini saqlang.");

        var chatId = (r.ChatId ?? string.Empty).Trim();
        if (chatId.StartsWith("https://t.me/", StringComparison.OrdinalIgnoreCase)) chatId = "@" + chatId[13..].Trim('/');
        else if (chatId.StartsWith("t.me/", StringComparison.OrdinalIgnoreCase)) chatId = "@" + chatId[5..].Trim('/');
        if (!ChatIdRegex.IsMatch(chatId))
            throw new ValidationException("Kanal manzili noto'g'ri. Masalan: @saya_kids_uzb");

        var name = TelegramText.Escape(settings.DisplayName ?? org.Name);
        var text = string.IsNullOrWhiteSpace(r.Text)
            ? $"🛍 <b>{name}</b> — endi Telegram ichida onlayn do'kon!\n\nKiyimlarni ko'ring, o'lcham va rangni tanlang, bir necha bosishda buyurtma bering 👇"
            : TelegramText.Escape(r.Text.Trim());
        if (text.Length > 3500) throw new ValidationException("Matn juda uzun.");

        var buttonText = string.IsNullOrWhiteSpace(r.ButtonText) ? "🛍 Do'konni ochish" : r.ButtonText.Trim();
        if (buttonText.Length > 40) throw new ValidationException("Tugma matni 40 belgidan oshmasin.");

        var link = r.DirectOpen ? DirectAppLink(username) : StartLink(username);
        if (!await _bot.SendMessageAsync(token, chatId, text, new TelegramButton(buttonText, link), ct))
            throw new ValidationException(
                $"Post yuborilmadi. Botni (@{username}) kanalga administrator qilib qo'shing va \"Xabar joylash\" huquqini bering.");
    }

    /// <summary>Bot tugmalari uchun — versiya bilan (keshni chetlab o'tadi).</summary>
    public string? BuildMiniAppUrl(string? slug) => BuildMiniAppUrl(_config.MiniAppUrl, slug, _config.MiniAppVersion);

    public static string? BuildMiniAppUrl(string? miniAppUrl, string? slug, string? version = null)
    {
        var baseUrl = miniAppUrl?.Trim();
        if (string.IsNullOrEmpty(baseUrl) || string.IsNullOrEmpty(slug)) return null;
        var sep = baseUrl.Contains('?') ? '&' : '?';
        var url = $"{baseUrl}{sep}store={Uri.EscapeDataString(slug)}";
        return string.IsNullOrEmpty(version) ? url : $"{url}&v={version}";
    }

    /// <summary>Botni ochadi; "Start" bosilganda bot "Do'konni ochish" tugmasini yuboradi. Har doim ishlaydi.</summary>
    public static string StartLink(string botUsername) => $"https://t.me/{botUsername}?start=shop";

    /// <summary>Mini App'ni to'g'ridan-to'g'ri ochadi — BotFather'da "Main Mini App" yoqilgan bo'lishi kerak.</summary>
    public static string DirectAppLink(string botUsername) => $"https://t.me/{botUsername}?startapp=shop";

    internal static IEnumerable<string> SplitChatIds(string? raw) =>
        (raw ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    internal static List<string> SplitCovers(string? raw) =>
        (raw ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private async Task<(Organization Org, OnlineStoreSettings? Settings)> LoadAsync(CancellationToken ct)
    {
        var orgId = _currentUser.OrganizationId ?? throw new ValidationException("Tashkilot aniqlanmadi.");
        var org = await _db.Organizations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orgId, ct)
                  ?? throw new NotFoundException("Tashkilot topilmadi.");
        var settings = await _db.OnlineStoreSettings.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.OrganizationId == orgId, ct);
        return (org, settings);
    }

    private TelegramStoreSettingsDto ToDto(Organization org, OnlineStoreSettings? s)
    {
        var token = s?.TelegramBotToken;
        return new TelegramStoreSettingsDto
        {
            Enabled = s?.TelegramMiniAppEnabled ?? false,
            StoreCategory = org.StoreCategory,
            Slug = s?.Slug,
            // BotFather'ga beriladigan doimiy manzil (versiyasiz).
            MiniAppUrl = BuildMiniAppUrl(_config.MiniAppUrl, s?.Slug),
            HasBotToken = !string.IsNullOrEmpty(token),
            BotTokenHint = token is { Length: > 4 } ? "…" + token[^4..] : null,
            BotUsername = s?.TelegramBotUsername,
            BotLink = s?.TelegramBotUsername is { Length: > 0 } u ? $"https://t.me/{u}" : null,
            StartLink = s?.TelegramBotUsername is { Length: > 0 } u2 ? StartLink(u2) : null,
            DirectAppLink = s?.TelegramBotUsername is { Length: > 0 } u3 ? DirectAppLink(u3) : null,
            NotifyChatIds = SplitChatIds(s?.TelegramNotifyChatIds).ToList(),
            DisplayName = s?.DisplayName,
            Description = s?.Description,
            LogoUrl = s?.LogoUrl,
            BrandColor = s?.BrandColor,
            CoverImageUrls = SplitCovers(s?.CoverImageUrls),
            SupportPhone = s?.SupportPhone,
            SupportTelegram = s?.SupportTelegram
        };
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>Telegram HTML matni uchun yordamchilar.</summary>
public static class TelegramText
{
    public static string Escape(string? text) =>
        (text ?? string.Empty).Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    /// <summary>1250000 → "1 250 000".</summary>
    public static string Money(decimal amount) =>
        Math.Round(amount, 0).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' ');
}
