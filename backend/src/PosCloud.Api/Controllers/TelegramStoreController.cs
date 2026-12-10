using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PosCloud.Api.Authorization;
using PosCloud.Application.Common.Authorization;
using PosCloud.Application.Features.ShopAuth;
using PosCloud.Application.Features.ShopAuth.Dtos;
using PosCloud.Application.Features.ShopCatalog;
using PosCloud.Application.Features.ShopCatalog.Dtos;
using PosCloud.Application.Features.Telegram;
using PosCloud.Application.Features.Telegram.Dtos;

namespace PosCloud.Api.Controllers;

/// <summary>
/// Do'kon admini: Telegram Mini App — bot ulash, buyurtma xabarlari chatlari, logo/rasmlar/tavsif.
/// SuperAdmin tashkilot sozlamasida "Telegram Mini App"ni yoqmaguncha faqat o'qiladi.
/// </summary>
[ApiController]
[Authorize]
[Route("api/online-store/telegram")]
public class TelegramStoreController : ControllerBase
{
    private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    private readonly ITelegramStoreService _service;

    public TelegramStoreController(ITelegramStoreService service)
    {
        _service = service;
    }

    [HttpGet]
    [HasPermission(Permissions.SalesView)]
    public async Task<ActionResult<TelegramStoreSettingsDto>> Get(CancellationToken ct) =>
        Ok(await _service.GetMineAsync(ct));

    [HttpPut]
    [HasPermission(Permissions.SettingsManage)]
    public async Task<ActionResult<TelegramStoreSettingsDto>> Update(UpdateTelegramStoreRequest request, CancellationToken ct) =>
        Ok(await _service.UpdateMineAsync(request, ct));

    /// <summary>Botga /start yozgan chatlar — buyurtma xabarlari uchun tanlanadi.</summary>
    [HttpGet("chats")]
    [HasPermission(Permissions.SettingsManage)]
    public async Task<ActionResult<IReadOnlyList<TelegramChatCandidateDto>>> GetChats(CancellationToken ct) =>
        Ok(await _service.GetChatCandidatesAsync(ct));

    [HttpPost("test")]
    [HasPermission(Permissions.SettingsManage)]
    public async Task<ActionResult<TelegramTestResultDto>> SendTest(CancellationToken ct) =>
        Ok(await _service.SendTestAsync(ct));

    /// <summary>Kanal/guruhga "Do'konni ochish" tugmali post yuboradi.</summary>
    [HttpPost("channel-post")]
    [HasPermission(Permissions.SettingsManage)]
    public async Task<IActionResult> SendChannelPost(TelegramChannelPostRequest request, CancellationToken ct)
    {
        await _service.SendChannelPostAsync(request, ct);
        return NoContent();
    }

    /// <summary>Logo yoki do'kon rasmini yuklaydi (5 MB gacha) va URL qaytaradi.</summary>
    [HttpPost("image")]
    [HasPermission(Permissions.SettingsManage)]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<ActionResult<UploadImageResponse>> UploadImage(IFormFile file, [FromServices] IWebHostEnvironment env,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "Fayl bo'sh." });

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedImageExtensions.Contains(ext))
            return BadRequest(new { error = "Faqat rasm (jpg, png, webp) yuklash mumkin." });

        var dir = Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"), "uploads", "stores");
        Directory.CreateDirectory(dir);
        var fileName = $"{Guid.NewGuid():N}{ext}";
        await using (var stream = System.IO.File.Create(Path.Combine(dir, fileName)))
            await file.CopyToAsync(stream, ct);

        return Ok(new UploadImageResponse($"/uploads/stores/{fileName}"));
    }
}

/// <summary>Telegram Mini App mijozi: kirish (initData + kontakt).</summary>
[ApiController]
[AllowAnonymous]
[Route("api/customer-auth/telegram")]
public class TelegramCustomerAuthController : ControllerBase
{
    private readonly IShopAuthService _service;

    public TelegramCustomerAuthController(IShopAuthService service)
    {
        _service = service;
    }

    /// <summary>
    /// Akkaunt bog'langan bo'lsa — tokenlar. Bo'lmasa { needsContact: true }: Mini App requestContact chaqirib,
    /// imzolangan javobni "contact" maydonida qayta yuboradi.
    /// </summary>
    [HttpPost]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("login")]
    public async Task<ActionResult<TelegramLoginResponse>> Login(TelegramLoginRequest request, CancellationToken ct) =>
        Ok(await _service.TelegramLoginAsync(request, ct));
}

/// <summary>Telegram Mini App do'koni: GET /api/shop/telegram-app/{slug} (tokensiz).</summary>
[ApiController]
[AllowAnonymous]
[Route("api/shop/telegram-app")]
public class ShopTelegramAppController : ControllerBase
{
    private readonly IShopCatalogService _service;

    public ShopTelegramAppController(IShopCatalogService service)
    {
        _service = service;
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<ShopStoreAppDto>> Get(string slug, CancellationToken ct) =>
        Ok(await _service.GetTelegramAppAsync(slug, ct));
}
