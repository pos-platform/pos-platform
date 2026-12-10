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

    public TelegramStoreService(IApplicationDbContext db, ICurrentUser currentUser, ITelegramBotApi bot, ITelegramConfig config)
    {
        _db = db;
        _currentUser = currentUser;
        _bot = bot;
        _config = config;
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
        var chats = await _bot.GetRecentChatsAsync(token, ct);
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

    public string? BuildMiniAppUrl(string? slug)
    {
        var baseUrl = _config.MiniAppUrl?.Trim();
        if (string.IsNullOrEmpty(baseUrl) || string.IsNullOrEmpty(slug)) return null;
        var sep = baseUrl.Contains('?') ? '&' : '?';
        return $"{baseUrl}{sep}store={Uri.EscapeDataString(slug)}";
    }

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
            MiniAppUrl = BuildMiniAppUrl(s?.Slug),
            HasBotToken = !string.IsNullOrEmpty(token),
            BotTokenHint = token is { Length: > 4 } ? "…" + token[^4..] : null,
            BotUsername = s?.TelegramBotUsername,
            BotLink = s?.TelegramBotUsername is { Length: > 0 } u ? $"https://t.me/{u}" : null,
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
