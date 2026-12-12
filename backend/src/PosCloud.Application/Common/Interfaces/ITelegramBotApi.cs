namespace PosCloud.Application.Common.Interfaces;

/// <summary>Bot haqida qisqa ma'lumot (getMe).</summary>
public sealed record TelegramBotInfo(long Id, string Username, string FirstName);

/// <summary>Botga yozgan chat (getUpdates'dan).</summary>
public sealed record TelegramChatInfo(long Id, string Title, string Type);

/// <summary>Botga kelgan yangilanish (getUpdates): kim yozdi va nima yozdi.</summary>
public sealed record TelegramUpdate(long UpdateId, TelegramChatInfo? Chat, string? Text);

/// <summary>Xabar ostidagi tugma: oddiy havola yoki Mini App (faqat shaxsiy chatda).</summary>
public sealed record TelegramButton(string Text, string Url, bool IsWebApp = false);

/// <summary>
/// Telegram Bot API (har do'konning o'z boti — token har chaqiruvda beriladi).
/// Xato bo'lsa istisno otmaydi: false/null qaytaradi va loglaydi (asosiy amal to'xtamasin).
/// </summary>
public interface ITelegramBotApi
{
    Task<TelegramBotInfo?> GetMeAsync(string botToken, CancellationToken ct = default);

    /// <param name="chatId">Raqamli ID (guruh — manfiy) yoki @kanal.</param>
    /// <param name="html">parse_mode=HTML matn.</param>
    Task<bool> SendMessageAsync(string botToken, string chatId, string html, TelegramButton? button = null,
        CancellationToken ct = default);

    /// <summary>Botga oxirgi yozgan chatlar (webhook o'rnatilmagan bo'lsa ishlaydi).</summary>
    Task<IReadOnlyList<TelegramChatInfo>> GetRecentChatsAsync(string botToken, CancellationToken ct = default);

    /// <summary>Bot menyusidagi tugma — Mini App'ni ochadi (barcha foydalanuvchilar uchun).</summary>
    Task<bool> SetMenuButtonAsync(string botToken, string text, string webAppUrl, CancellationToken ct = default);

    /// <summary>Yangi yangilanishlar (offset — oxirgi qayta ishlangan update_id + 1). Xato bo'lsa null.</summary>
    Task<IReadOnlyList<TelegramUpdate>?> GetUpdatesAsync(string botToken, long offset, CancellationToken ct = default);
}

/// <summary>
/// Bot polling xizmati ko'rgan chatlar (xotirada). getUpdates navbatini polling o'qib bo'lgani uchun
/// "Chatlarni topish" shu ro'yxatdan foydalanadi.
/// </summary>
public interface ITelegramChatRegistry
{
    void Remember(string botToken, TelegramChatInfo chat);
    IReadOnlyList<TelegramChatInfo> Get(string botToken);
}

/// <summary>Telegram sozlamalari (appsettings: Telegram:MiniAppUrl, Telegram:AdminPanelUrl).</summary>
public interface ITelegramConfig
{
    /// <summary>Mini App manzili (HTTPS), masalan https://pos.example.uz/tg/. Bo'sh — menyu tugmasi o'rnatilmaydi.</summary>
    string? MiniAppUrl { get; }

    /// <summary>Admin panel manzili — yangi buyurtma xabaridagi "Ochish" tugmasi uchun (ixtiyoriy).</summary>
    string? AdminPanelUrl { get; }

    /// <summary>
    /// Mini App build versiyasi (wwwroot/tg/index.html o'zgargan vaqt). Bot tugmalaridagi manzilga &amp;v=... bo'lib
    /// qo'shiladi — har deploy'da manzil o'zgaradi va Telegram eski nusxani keshdan ochmaydi.
    /// </summary>
    string? MiniAppVersion { get; }
}
