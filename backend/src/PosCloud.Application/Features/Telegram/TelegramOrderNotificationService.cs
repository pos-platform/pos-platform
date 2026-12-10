using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PosCloud.Application.Common.Interfaces;
using PosCloud.Domain.Entities;
using PosCloud.Domain.Enums;

namespace PosCloud.Application.Features.Telegram;

/// <summary>Navbatdagi Telegram xabari: yangi buyurtma (do'konga) yoki holat o'zgarishi (mijozga).</summary>
public sealed record TelegramOrderEvent(Guid OrderId, bool IsNew);

/// <summary>Telegram xabarlari navbati — so'rov ichida faqat navbatga qo'yiladi, yuborish fon vazifasida.</summary>
public interface ITelegramOrderQueue
{
    void Enqueue(TelegramOrderEvent evt);
}

public interface ITelegramOrderNotificationService
{
    Task HandleAsync(TelegramOrderEvent evt, CancellationToken ct = default);
}

/// <summary>
/// Do'kon boti orqali xabarlar:
/// 1) Yangi buyurtma (mobil ilova yoki Mini App'dan) — do'kon ulagan chatlarga (egasi, menejer, guruh) to'liq tafsilot bilan.
/// 2) Do'kon holatni o'zgartirdi — Telegram orqali kirgan mijozga shaxsiy xabar.
/// Bot ulanmagan yoki Mini App o'chiq bo'lsa hech narsa yuborilmaydi.
/// </summary>
public class TelegramOrderNotificationService : ITelegramOrderNotificationService
{
    private readonly IApplicationDbContext _db;
    private readonly ITelegramBotApi _bot;
    private readonly ITelegramConfig _config;
    private readonly ITelegramStoreService _store;

    public TelegramOrderNotificationService(IApplicationDbContext db, ITelegramBotApi bot, ITelegramConfig config,
        ITelegramStoreService store)
    {
        _db = db;
        _bot = bot;
        _config = config;
        _store = store;
    }

    public async Task HandleAsync(TelegramOrderEvent evt, CancellationToken ct = default)
    {
        var order = await _db.OnlineOrders.IgnoreQueryFilters().AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.Branch)
            .FirstOrDefaultAsync(o => o.Id == evt.OrderId, ct);
        if (order?.OrganizationId is not { } orgId) return;

        var settings = await _db.OnlineStoreSettings.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(s => s.OrganizationId == orgId, ct);
        if (settings is not { TelegramMiniAppEnabled: true, TelegramBotToken: { Length: > 0 } token }) return;

        if (evt.IsNew)
        {
            var text = BuildNewOrderText(order);
            var button = BuildAdminButton(order);
            foreach (var chatId in TelegramStoreService.SplitChatIds(settings.TelegramNotifyChatIds))
                await _bot.SendMessageAsync(token, chatId, text, button, ct);
            return;
        }

        var tgUserId = await _db.ShopUsers.IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.Id == order.ShopUserId)
            .Select(u => u.TelegramUserId)
            .FirstOrDefaultAsync(ct);
        if (tgUserId is not { } chat) return;

        var statusText = CustomerStatusText(order);
        if (statusText is null) return;

        var url = _store.BuildMiniAppUrl(settings.Slug);
        var orderButton = url is null ? null : new TelegramButton("📦 Buyurtmani ko'rish", $"{url}&order={order.Id}", IsWebApp: true);
        await _bot.SendMessageAsync(token, chat.ToString(CultureInfo.InvariantCulture), statusText, orderButton, ct);
    }

    private TelegramButton? BuildAdminButton(OnlineOrder order)
    {
        var admin = _config.AdminPanelUrl?.Trim().TrimEnd('/');
        return string.IsNullOrEmpty(admin) ? null : new TelegramButton("🗂 Admin panelda ochish", $"{admin}/online-orders?order={order.Id}");
    }

    internal static string BuildNewOrderText(OnlineOrder o)
    {
        var e = TelegramText.Escape;
        var sb = new StringBuilder();
        var source = o.Channel == OrderChannel.Telegram ? "Telegram" : "Mobil ilova";
        sb.Append("🛍 <b>Yangi buyurtma #").Append(o.Number).Append("</b>  · ").Append(source).Append('\n');
        if (o.Branch is { } b) sb.Append("🏪 ").Append(e(b.Name)).Append('\n');
        sb.Append('\n');
        sb.Append("👤 ").Append(e(o.CustomerName)).Append('\n');
        sb.Append("📞 ").Append(e(o.CustomerPhone)).Append('\n');

        if (o.FulfillmentType == FulfillmentType.Delivery)
        {
            sb.Append("🚚 Yetkazib berish: ").Append(e(o.AddressLine));
            var extra = new[]
            {
                o.Entrance is { Length: > 0 } en ? $"{en}-podyezd" : null,
                o.Floor is { Length: > 0 } fl ? $"{fl}-qavat" : null,
                o.Apartment is { Length: > 0 } ap ? $"{ap}-xonadon" : null,
                o.Landmark
            }.Where(x => !string.IsNullOrWhiteSpace(x));
            var extraText = string.Join(", ", extra);
            if (extraText.Length > 0) sb.Append(" (").Append(e(extraText)).Append(')');
            sb.Append('\n');
            if (o.Latitude is { } lat && o.Longitude is { } lng)
                sb.Append("🗺 <a href=\"https://maps.google.com/?q=")
                  .Append(lat.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(lng.ToString(CultureInfo.InvariantCulture)).Append("\">Xaritada</a>\n");
        }
        else
        {
            sb.Append("🏃 Olib ketish (do'kondan)\n");
        }

        sb.Append('\n');
        foreach (var item in o.Items.Where(i => !i.IsRemoved))
        {
            sb.Append("• ").Append(e(item.ProductName)).Append(" × ")
              .Append(item.Quantity.ToString("0.###", CultureInfo.InvariantCulture))
              .Append(" = ").Append(TelegramText.Money(item.LineTotal)).Append('\n');
        }
        sb.Append('\n');
        if (o.DeliveryFee > 0) sb.Append("Yetkazish: ").Append(TelegramText.Money(o.DeliveryFee)).Append(" so'm\n");
        if (o.PromoDiscount > 0) sb.Append("Promokod: −").Append(TelegramText.Money(o.PromoDiscount)).Append(" so'm\n");
        sb.Append("💰 <b>Jami: ").Append(TelegramText.Money(o.TotalAmount)).Append(" so'm</b>\n");
        sb.Append("💳 To'lov: ").Append(PaymentText(o)).Append('\n');
        if (o.Comment is { Length: > 0 } c) sb.Append("💬 ").Append(e(c)).Append('\n');
        return sb.ToString();
    }

    private static string PaymentText(OnlineOrder o) => o.PaymentMethod switch
    {
        PaymentMethod.Cash => "Naqd",
        PaymentMethod.Card => "Karta (yetkazilganda)",
        PaymentMethod.Transfer => o.OnlinePaymentProvider is { } p ? p.ToString() : "Kartaga o'tkazma",
        _ => o.PaymentMethod.ToString()
    };

    internal static string? CustomerStatusText(OnlineOrder o)
    {
        var n = $"#{o.Number}";
        return o.Status switch
        {
            OnlineOrderStatus.Accepted => $"✅ Buyurtma {n} qabul qilindi. Tez orada tayyorlaymiz.",
            OnlineOrderStatus.Picking => $"📦 Buyurtma {n} yig'ilmoqda.",
            OnlineOrderStatus.Ready => $"🎁 Buyurtma {n} tayyor.",
            OnlineOrderStatus.AwaitingTransfer => $"💳 Buyurtma {n} tayyor — to'lovni amalga oshiring.",
            OnlineOrderStatus.OnTheWay => o.CourierName is { Length: > 0 } courier
                ? $"🚚 Buyurtma {n} yo'lda. Kuryer: {TelegramText.Escape(courier)} {TelegramText.Escape(o.CourierPhone)}"
                : $"🚚 Buyurtma {n} yo'lda.",
            OnlineOrderStatus.ReadyForPickup => $"🏪 Buyurtma {n} tayyor — do'kondan olib ketishingiz mumkin.",
            OnlineOrderStatus.Delivered => $"🎉 Buyurtma {n} yetkazildi. Xaridingiz uchun rahmat!",
            OnlineOrderStatus.Rejected or OnlineOrderStatus.Cancelled =>
                $"❌ Buyurtma {n} bekor qilindi." + (o.CancelReason is { Length: > 0 } r ? $"\nSabab: {TelegramText.Escape(r)}" : ""),
            _ => null
        };
    }
}
