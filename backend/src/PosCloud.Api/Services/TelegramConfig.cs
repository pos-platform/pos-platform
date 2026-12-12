using PosCloud.Application.Common.Interfaces;

namespace PosCloud.Api.Services;

/// <summary>appsettings / env: Telegram__MiniAppUrl, Telegram__AdminPanelUrl.</summary>
public class TelegramConfig : ITelegramConfig
{
    public string? MiniAppUrl { get; }
    public string? AdminPanelUrl { get; }

    private readonly string _miniAppIndex;

    /// <summary>Har chaqiruvda o'qiladi: faqat mini app deploy qilinsa ham (backend qayta ishga tushmasa) yangilanadi.</summary>
    public string? MiniAppVersion
    {
        get
        {
            var info = new FileInfo(_miniAppIndex);
            return info.Exists ? info.LastWriteTimeUtc.ToString("yyMMddHHmmss") : null;
        }
    }

    public TelegramConfig(IConfiguration config, IWebHostEnvironment env)
    {
        _miniAppIndex = Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"), "tg", "index.html");
        MiniAppUrl = string.IsNullOrWhiteSpace(config["Telegram:MiniAppUrl"]) ? null : config["Telegram:MiniAppUrl"]!.Trim();
        AdminPanelUrl = string.IsNullOrWhiteSpace(config["Telegram:AdminPanelUrl"]) ? null : config["Telegram:AdminPanelUrl"]!.Trim();
    }
}
