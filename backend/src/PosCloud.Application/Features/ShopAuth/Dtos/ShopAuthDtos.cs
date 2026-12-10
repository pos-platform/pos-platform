using System.ComponentModel.DataAnnotations;

namespace PosCloud.Application.Features.ShopAuth.Dtos;

public class SendOtpRequest
{
    /// <summary>Telefon: "+998901234567", "998901234567" yoki "901234567".</summary>
    [Required]
    [MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

    /// <summary>true — Telegram o'rniga darhol SMS yuborilsin.</summary>
    public bool PreferSms { get; set; }
}

public class SendOtpResponse
{
    public string Phone { get; set; } = string.Empty;

    /// <summary>telegram | sms | log</summary>
    public string Channel { get; set; } = string.Empty;

    public int CodeLength { get; set; }
    public int ExpiresInSeconds { get; set; }

    /// <summary>Shuncha soniyadan keyin qayta so'rash mumkin.</summary>
    public int ResendAfterSeconds { get; set; }
}

public class VerifyOtpRequest
{
    [Required]
    [MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [MaxLength(10)]
    public string Code { get; set; } = string.Empty;
}

public class RefreshTokenRequest
{
    [Required]
    [MaxLength(200)]
    public string RefreshToken { get; set; } = string.Empty;
}

/// <summary>Chiqish: refresh token + ixtiyoriy shu qurilmaning push tokeni (o'chiriladi).</summary>
public class LogoutRequest : RefreshTokenRequest
{
    [MaxLength(512)]
    public string? DeviceToken { get; set; }
}

public class ShopAuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; set; }
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime RefreshTokenExpiresAt { get; set; }
    public ShopUserDto User { get; set; } = new();
}

public class ShopUserDto
{
    public Guid Id { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }

    /// <summary>false — ilova ism so'rash ekranini ko'rsatadi.</summary>
    public bool ProfileCompleted { get; set; }
}

/// <summary>Telegram Mini App orqali kirish.</summary>
public class TelegramLoginRequest
{
    /// <summary>Do'kon slug'i (Mini App havolasidagi ?store=...).</summary>
    [Required, MaxLength(40)]
    public string Slug { get; set; } = string.Empty;

    /// <summary>Telegram.WebApp.initData (xom satr).</summary>
    [Required, MaxLength(4096)]
    public string InitData { get; set; } = string.Empty;

    /// <summary>
    /// Telegram.WebApp.requestContact javobining xom (imzolangan) satri — birinchi kirishda telefonni tasdiqlash uchun.
    /// </summary>
    [MaxLength(4096)]
    public string? Contact { get; set; }
}

public class TelegramLoginResponse
{
    /// <summary>true — bu Telegram akkaunti hali bog'lanmagan: Mini App telefon raqamini so'rashi kerak.</summary>
    public bool NeedsContact { get; set; }

    public ShopAuthResponse? Auth { get; set; }
}
