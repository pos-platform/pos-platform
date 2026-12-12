using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using PosCloud.Application.Common.Interfaces;
using PosCloud.Application.Features.Telegram;

namespace PosCloud.Api.Background;

/// <summary>Polling ko'rgan chatlar (bot ID bo'yicha, xotirada; har botga 50 tagacha).</summary>
public class TelegramChatRegistry : ITelegramChatRegistry
{
    private const int MaxPerBot = 50;
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<long, (TelegramChatInfo Chat, DateTime Seen)>> _chats = new();

    public void Remember(string botToken, TelegramChatInfo chat)
    {
        var chats = _chats.GetOrAdd(BotKey(botToken), _ => new());
        chats[chat.Id] = (chat, DateTime.UtcNow);
        if (chats.Count > MaxPerBot)
        {
            foreach (var old in chats.OrderBy(c => c.Value.Seen).Take(chats.Count - MaxPerBot).ToList())
                chats.TryRemove(old.Key, out _);
        }
    }

    public IReadOnlyList<TelegramChatInfo> Get(string botToken) =>
        _chats.TryGetValue(BotKey(botToken), out var chats)
            ? chats.Values.OrderByDescending(c => c.Seen).Select(c => c.Chat).ToList()
            : [];

    /// <summary>Tokenning ":" gacha qismi — bot ID (token xotirada kalit sifatida saqlanmaydi).</summary>
    internal static string BotKey(string botToken) => botToken.Split(':')[0];
}

/// <summary>
/// Har do'kon botiga kelgan xabarlarni o'qiydi (getUpdates, webhook'siz):
/// /start va boshqa shaxsiy xabarlarga "🛍 Do'konni ochish" tugmasi bilan javob beradi,
/// chatlarni "Chatlarni topish" uchun eslab qoladi va bot menyusidagi "Do'kon" tugmasini o'rnatadi.
/// </summary>
public class TelegramBotPollingService : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan BotsRefresh = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ErrorBackoff = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ITelegramBotApi _bot;
    private readonly ITelegramConfig _config;
    private readonly ITelegramChatRegistry _registry;
    private readonly ILogger<TelegramBotPollingService> _logger;

    private readonly Dictionary<string, long> _offsets = new();
    private readonly Dictionary<string, DateTime> _pausedUntil = new();
    private readonly HashSet<string> _menuSet = new();
    private List<StoreBot> _bots = [];
    private DateTime _botsLoadedAt = DateTime.MinValue;

    private sealed record StoreBot(string Token, string Slug, string Name, string? SupportTelegram, string? SupportPhone);

    public TelegramBotPollingService(IServiceScopeFactory scopeFactory, ITelegramBotApi bot, ITelegramConfig config,
        ITelegramChatRegistry registry, ILogger<TelegramBotPollingService> logger)
    {
        _scopeFactory = scopeFactory;
        _bot = bot;
        _config = config;
        _registry = registry;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Ilova to'liq ishga tushib olsin.
        try { await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (DateTime.UtcNow - _botsLoadedAt > BotsRefresh) await LoadBotsAsync(stoppingToken);
                foreach (var bot in _bots) await PollAsync(bot, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Telegram bot polling xatosi");
            }

            try { await Task.Delay(PollInterval, stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task LoadBotsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var rows = await db.OnlineStoreSettings.IgnoreQueryFilters().AsNoTracking()
            .Where(s => s.TelegramMiniAppEnabled && s.TelegramBotToken != null && s.Slug != null)
            .Select(s => new
            {
                s.TelegramBotToken,
                s.Slug,
                s.DisplayName,
                s.SupportTelegram,
                s.SupportPhone,
                OrgName = db.Organizations.IgnoreQueryFilters()
                    .Where(o => o.Id == s.OrganizationId && o.IsActive).Select(o => o.Name).FirstOrDefault()
            })
            .ToListAsync(ct);

        _bots = rows.Where(r => r.OrgName != null)
            .Select(r => new StoreBot(r.TelegramBotToken!, r.Slug!, r.DisplayName ?? r.OrgName!, r.SupportTelegram, r.SupportPhone))
            .ToList();
        _botsLoadedAt = DateTime.UtcNow;
    }

    private async Task PollAsync(StoreBot store, CancellationToken ct)
    {
        var key = TelegramChatRegistry.BotKey(store.Token);
        if (_pausedUntil.TryGetValue(key, out var until) && until > DateTime.UtcNow) return;

        var url = TelegramStoreService.BuildMiniAppUrl(_config.MiniAppUrl, store.Slug, _config.MiniAppVersion);
        if (url is null) return;

        // Menyu tugmasi: token yoki manzil o'zgarsa qayta o'rnatiladi.
        var menuKey = store.Token + "|" + url;
        if (!_menuSet.Contains(menuKey) && await _bot.SetMenuButtonAsync(store.Token, "🛍 Do'kon", url, ct))
            _menuSet.Add(menuKey);

        var updates = await _bot.GetUpdatesAsync(store.Token, _offsets.GetValueOrDefault(key), ct);
        if (updates is null)
        {
            // Token bekor qilingan yoki webhook o'rnatilgan — log to'lib ketmasin.
            _pausedUntil[key] = DateTime.UtcNow + ErrorBackoff;
            return;
        }
        if (updates.Count == 0) return;

        var replied = new HashSet<long>();
        foreach (var update in updates)
        {
            if (update.Chat is { } chat)
            {
                _registry.Remember(store.Token, chat);
                // Bir chatga bir partiyada bitta javob (bot to'xtab turgan paytdagi /start'lar ko'payib ketmasin).
                if (chat.Type == "private" && !string.IsNullOrWhiteSpace(update.Text) && replied.Add(chat.Id))
                    await ReplyAsync(store, chat.Id, update.Text!, url, ct);
            }
        }
        _offsets[key] = updates.Max(u => u.UpdateId) + 1;
    }

    private Task ReplyAsync(StoreBot store, long chatId, string text, string url, CancellationToken ct)
    {
        var name = TelegramText.Escape(store.Name);
        var isStart = text.TrimStart().StartsWith("/start", StringComparison.OrdinalIgnoreCase);

        var contact = new List<string>();
        if (!string.IsNullOrWhiteSpace(store.SupportTelegram)) contact.Add("@" + TelegramText.Escape(store.SupportTelegram));
        if (!string.IsNullOrWhiteSpace(store.SupportPhone)) contact.Add(TelegramText.Escape(store.SupportPhone));
        var contactLine = contact.Count > 0 ? $"\n\n💬 Savollar uchun: {string.Join(" · ", contact)}" : string.Empty;

        var html = isStart
            ? $"👋 Assalomu alaykum! <b>{name}</b> onlayn do'koniga xush kelibsiz.\n\n" +
              "Mahsulotlarni ko'rish va buyurtma berish uchun pastdagi tugmani bosing 👇" + contactLine
            : "Buyurtma berish uchun do'konni oching 👇" + contactLine;

        return _bot.SendMessageAsync(store.Token, chatId.ToString(), html, new TelegramButton("🛍 Do'konni ochish", url, IsWebApp: true), ct);
    }
}
