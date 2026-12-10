using System.ComponentModel.DataAnnotations;
using PosCloud.Domain.Enums;

namespace PosCloud.Application.Features.Telegram.Dtos;

/// <summary>Do'kon admini: Telegram Mini App sozlamalari. Bot tokeni hech qachon qaytarilmaydi.</summary>
public class TelegramStoreSettingsDto
{
    /// <summary>SuperAdmin ruxsat berganmi. false bo'lsa bo'lim faqat o'qish uchun.</summary>
    public bool Enabled { get; set; }

    public StoreCategory StoreCategory { get; set; }

    public string? Slug { get; set; }

    /// <summary>Do'kon ochiladigan to'liq havola (Mini App URL + ?store=slug). Konfiguratsiya bo'lmasa null.</summary>
    public string? MiniAppUrl { get; set; }

    public bool HasBotToken { get; set; }

    /// <summary>Tokenning oxirgi 4 belgisi — qaysi bot ulanganini tanish uchun.</summary>
    public string? BotTokenHint { get; set; }
    public string? BotUsername { get; set; }

    /// <summary>Mijozlar uchun havola: https://t.me/{bot}.</summary>
    public string? BotLink { get; set; }

    /// <summary>t.me/bot?start=shop — kanal/Instagram uchun (har doim ishlaydi).</summary>
    public string? StartLink { get; set; }

    /// <summary>t.me/bot?startapp=shop — Mini App darhol ochiladi (BotFather'da Main Mini App yoqilganda).</summary>
    public string? DirectAppLink { get; set; }

    public List<string> NotifyChatIds { get; set; } = new();

    // Do'kon ko'rinishi (Mini App'da chiqadi; mobil ilova bilan umumiy maydonlar).
    public string? DisplayName { get; set; }
    public string? Description { get; set; }
    public string? LogoUrl { get; set; }
    public string? BrandColor { get; set; }
    public List<string> CoverImageUrls { get; set; } = new();
    public string? SupportPhone { get; set; }
    public string? SupportTelegram { get; set; }
}

public class UpdateTelegramStoreRequest
{
    /// <summary>Null — o'zgarmaydi; bo'sh satr — botni uzish; aks holda yangi token (getMe bilan tekshiriladi).</summary>
    [MaxLength(100)]
    public string? BotToken { get; set; }

    [MaxLength(20)]
    public List<string> NotifyChatIds { get; set; } = new();

    [MaxLength(200)]
    public string? DisplayName { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    [MaxLength(500)]
    public string? LogoUrl { get; set; }

    [MaxLength(7)]
    public string? BrandColor { get; set; }

    [MaxLength(10)]
    public List<string> CoverImageUrls { get; set; } = new();

    [MaxLength(20)]
    public string? SupportPhone { get; set; }

    [MaxLength(33)]
    public string? SupportTelegram { get; set; }
}

/// <summary>Kanalga "Do'konni ochish" tugmali post.</summary>
public class TelegramChannelPostRequest
{
    /// <summary>@kanal, t.me/kanal yoki -100... ID.</summary>
    [MaxLength(100)]
    public string? ChatId { get; set; }

    /// <summary>Bo'sh — standart matn.</summary>
    [MaxLength(3000)]
    public string? Text { get; set; }

    [MaxLength(40)]
    public string? ButtonText { get; set; }

    /// <summary>true — t.me/bot?startapp (Mini App darhol ochiladi; BotFather'da Main Mini App kerak).</summary>
    public bool DirectOpen { get; set; }
}

/// <summary>"Chatni ulash": botga /start yozgan chatlar ro'yxati.</summary>
public class TelegramChatCandidateDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsConnected { get; set; }
}

public class TelegramTestResultDto
{
    public int Sent { get; set; }
    public int Failed { get; set; }
}
