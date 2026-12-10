namespace PosCloud.Domain.Enums;

/// <summary>Online buyurtma qayerdan kelgani.</summary>
public enum OrderChannel
{
    /// <summary>Mobil ilova (Xo'ja Market yoki white-label).</summary>
    MobileApp = 0,

    /// <summary>Telegram Mini App.</summary>
    Telegram = 1
}
