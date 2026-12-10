using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using PosCloud.Api.Authentication;
using PosCloud.Api.Background;
using PosCloud.Application.Common.Interfaces;
using PosCloud.Application.Features.ShopAuth;
using PosCloud.Application.Features.ShopPush.Dtos;
using PosCloud.Domain.Entities;
using PosCloud.Domain.Enums;

namespace PosCloud.Api.Hubs;

/// <summary>
/// Online buyurtmalar hub'i (<c>/hubs/orders</c>). Token query'da: <c>?access_token=...</c>.
/// Ulanishda guruh avtomatik tanlanadi (klient guruh so'ray olmaydi — boshqa filial/mijoz xabarini eshitib bo'lmaydi):
/// xodim filialga biriktirilgan bo'lsa <c>branch:{id}</c>, aks holda <c>org:{id}</c>; mijoz — <c>shop-user:{id}</c>.
/// Xodimga: <c>OrderCreated</c>, <c>OrderUpdated</c>; mijozga: <c>OrderStatusChanged</c>.
/// </summary>
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme + "," + ShopAuthDefaults.Scheme)]
public class OrdersHub : Hub
{
    public const string Path = "/hubs/orders";

    public static string BranchGroup(Guid id) => $"branch:{id}";
    public static string OrgGroup(Guid id) => $"org:{id}";
    public static string ShopUserGroup(Guid id) => $"shop-user:{id}";
    public static string CourierGroup(Guid id) => $"courier:{id}";

    public override async Task OnConnectedAsync()
    {
        var user = Context.User;
        if (user?.IsInRole(ShopRoles.Customer) == true)
        {
            if (Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub"), out var shopUserId))
                await Groups.AddToGroupAsync(Context.ConnectionId, ShopUserGroup(shopUserId));
        }
        else if (user?.IsInRole(nameof(UserRole.Courier)) == true)
        {
            // Kuryer faqat o'z guruhida — filial xodimlari xabarlarini eshitmaydi.
            if (Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var courierId))
                await Groups.AddToGroupAsync(Context.ConnectionId, CourierGroup(courierId));
        }
        else if (user is not null)
        {
            if (Guid.TryParse(user.FindFirstValue("branchId"), out var branchId))
                await Groups.AddToGroupAsync(Context.ConnectionId, BranchGroup(branchId));
            else if (Guid.TryParse(user.FindFirstValue("organizationId"), out var orgId))
                await Groups.AddToGroupAsync(Context.ConnectionId, OrgGroup(orgId));
        }

        await base.OnConnectedAsync();
    }
}

/// <summary>Xabar tarkibi (shaxsiy ma'lumotsiz).</summary>
public record OrderEvent(Guid Id, int Number, Guid BranchId, OnlineOrderStatus Status, OrderPaymentStatus PaymentStatus,
    FulfillmentType FulfillmentType, decimal TotalAmount);

/// <summary>
/// SignalR xabari + (do'kon holatni o'zgartirganda) mijozga push bildirishnoma.
/// Push navbatga qo'yiladi va fon vazifasida yuboriladi — so'rov kutmaydi va xato so'rovga o'tmaydi.
/// </summary>
public class SignalROnlineOrderNotifier : IOnlineOrderNotifier
{
    private readonly IHubContext<OrdersHub> _hub;
    private readonly OrderPushQueue _pushQueue;
    private readonly IShopPushQueue _shopPush;
    private readonly PosCloud.Application.Features.Telegram.ITelegramOrderQueue _telegram;
    private readonly ILogger<SignalROnlineOrderNotifier> _logger;

    public SignalROnlineOrderNotifier(IHubContext<OrdersHub> hub, OrderPushQueue pushQueue, IShopPushQueue shopPush,
        PosCloud.Application.Features.Telegram.ITelegramOrderQueue telegram, ILogger<SignalROnlineOrderNotifier> logger)
    {
        _hub = hub;
        _pushQueue = pushQueue;
        _shopPush = shopPush;
        _telegram = telegram;
        _logger = logger;
    }

    public async Task OrderChangedAsync(OnlineOrder order, bool isNew, bool pushToCustomer, CancellationToken ct = default)
    {
        // Telegram: yangi buyurtma — do'kon chatlariga; do'kon holatni o'zgartirdi — mijozga (bot ulangan bo'lsa).
        if (isNew || (pushToCustomer && order.Status != OnlineOrderStatus.New))
            _telegram.Enqueue(new PosCloud.Application.Features.Telegram.TelegramOrderEvent(order.Id, isNew));

        // Yangi buyurtma (mijozning o'zi yaratgan) uchun push yo'q.
        if (pushToCustomer && !isNew && order.Status != OnlineOrderStatus.New)
        {
            try
            {
                _pushQueue.Enqueue(new OrderStatusPush(order.Id, order.ShopUserId, order.Number, order.Status,
                    order.FulfillmentType, order.CancelReason, order.CourierName, order.CourierPhone,
                    // Cashback Delivered'da yoziladi — savdo shu kontekstda kuzatilgan bo'lsa navigatsiyadan olinadi.
                    order.Status == OnlineOrderStatus.Delivered ? order.Sale?.LoyaltyPointsEarned : null));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Push navbatga qo'yilmadi: {OrderId}", order.Id);
            }
        }

        try
        {
            var evt = new OrderEvent(order.Id, order.Number, order.BranchId, order.Status,
                order.PaymentStatus, order.FulfillmentType, order.TotalAmount);

            var staffGroups = new List<string> { OrdersHub.BranchGroup(order.BranchId) };
            if (order.OrganizationId is { } orgId) staffGroups.Add(OrdersHub.OrgGroup(orgId));

            await _hub.Clients.Groups(staffGroups).SendAsync(isNew ? "OrderCreated" : "OrderUpdated", evt, ct);
            await _hub.Clients.Group(OrdersHub.ShopUserGroup(order.ShopUserId)).SendAsync("OrderStatusChanged", evt, ct);
            if (order.CourierUserId is { } courierId)
                await _hub.Clients.Group(OrdersHub.CourierGroup(courierId)).SendAsync("OrderUpdated", evt, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Online buyurtma xabari yuborilmadi: {OrderId}", order.Id);
        }
    }

    public async Task CourierAssignedAsync(OnlineOrder order, CancellationToken ct = default)
    {
        if (order.CourierUserId is not { } courierId) return;
        try
        {
            var evt = new OrderEvent(order.Id, order.Number, order.BranchId, order.Status,
                order.PaymentStatus, order.FulfillmentType, order.TotalAmount);
            await _hub.Clients.Group(OrdersHub.CourierGroup(courierId)).SendAsync("CourierOrderAssigned", evt, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Kuryerga xabar yuborilmadi: {OrderId}", order.Id);
        }
    }

    public async Task ReturnChangedAsync(OnlineReturn ret, bool isNew, bool pushToCustomer, CancellationToken ct = default)
    {
        if (pushToCustomer)
        {
            try
            {
                _shopPush.Enqueue(ReturnPushTexts.Build(ret));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Qaytarish push'i navbatga qo'yilmadi: {ReturnId}", ret.Id);
            }
        }

        try
        {
            var evt = new ReturnEvent(ret.Id, ret.Number, ret.BranchId, ret.Status);
            var staffGroups = new List<string> { OrdersHub.BranchGroup(ret.BranchId) };
            if (ret.OrganizationId is { } orgId) staffGroups.Add(OrdersHub.OrgGroup(orgId));

            await _hub.Clients.Groups(staffGroups).SendAsync(isNew ? "ReturnCreated" : "ReturnUpdated", evt, ct);
            await _hub.Clients.Group(OrdersHub.ShopUserGroup(ret.ShopUserId)).SendAsync("ReturnStatusChanged", evt, ct);
            if (ret.CourierId is { } courierId)
                await _hub.Clients.Group(OrdersHub.CourierGroup(courierId)).SendAsync("ReturnUpdated", evt, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Qaytarish xabari yuborilmadi: {ReturnId}", ret.Id);
        }
    }

    public async Task CourierOfferAsync(Guid courierUserId, CourierOfferEvent evt, CancellationToken ct = default)
    {
        try
        {
            await _hub.Clients.Group(OrdersHub.CourierGroup(courierUserId)).SendAsync("CourierOffer", evt, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Kuryerga taklif yuborilmadi: {OrderId}", evt.OrderId);
        }
    }

    public async Task CourierOfferClosedAsync(Guid orderId, IReadOnlyCollection<Guid> courierUserIds, CancellationToken ct = default)
    {
        if (courierUserIds.Count == 0) return;
        try
        {
            await _hub.Clients.Groups(courierUserIds.Select(OrdersHub.CourierGroup).ToList())
                .SendAsync("CourierOfferClosed", new { orderId }, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Taklif yopilgani xabari yuborilmadi: {OrderId}", orderId);
        }
    }
}

/// <summary>Qaytarish xabari tarkibi (shaxsiy ma'lumotsiz).</summary>
public record ReturnEvent(Guid Id, int Number, Guid BranchId, OnlineReturnStatus Status);

/// <summary>Qaytarish holati push matnlari (uz/ru), data: type=return_status, returnId.</summary>
public static class ReturnPushTexts
{
    public static ShopUserPush Build(OnlineReturn r)
    {
        var (uz, ru) = r.Status switch
        {
            OnlineReturnStatus.Approved => ("Qaytarish so'rovingiz tasdiqlandi", "Ваш запрос на возврат одобрен"),
            OnlineReturnStatus.PickupAssigned => ("Kuryer qaytarishni olib ketadi", "Курьер заберёт возврат"),
            OnlineReturnStatus.PickedUp => ("Kuryer tovarni oldi", "Курьер забрал товар"),
            OnlineReturnStatus.Received => ("Tovar do'konga yetib keldi", "Товар получен магазином"),
            OnlineReturnStatus.Refunded => ("Pul qaytarildi", "Деньги возвращены"),
            OnlineReturnStatus.Rejected => ("Qaytarish so'rovi rad etildi", "Запрос на возврат отклонён"),
            OnlineReturnStatus.Cancelled => ("Qaytarish bekor qilindi", "Возврат отменён"),
            _ => ("Qaytarish holati o'zgardi", "Статус возврата изменён")
        };
        return new ShopUserPush(r.ShopUserId, $"Qaytarish #{r.Number}", uz, $"Возврат #{r.Number}", ru,
            new Dictionary<string, string> { ["type"] = "return_status", ["returnId"] = r.Id.ToString() });
    }
}
