using PosCloud.Application.Common.Interfaces;

namespace PosCloud.Api.Services;

/// <summary>appsettings / env: Telegram__MiniAppUrl, Telegram__AdminPanelUrl.</summary>
public class TelegramConfig : ITelegramConfig
{
    public string? MiniAppUrl { get; }
    public string? AdminPanelUrl { get; }

    public TelegramConfig(IConfiguration config)
    {
        MiniAppUrl = string.IsNullOrWhiteSpace(config["Telegram:MiniAppUrl"]) ? null : config["Telegram:MiniAppUrl"]!.Trim();
        AdminPanelUrl = string.IsNullOrWhiteSpace(config["Telegram:AdminPanelUrl"]) ? null : config["Telegram:AdminPanelUrl"]!.Trim();
    }
}
