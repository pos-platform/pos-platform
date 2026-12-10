using System.ComponentModel.DataAnnotations;
using PosCloud.Domain.Entities;
using PosCloud.Domain.Enums;

namespace PosCloud.Application.Features.OnlineOrders.Dtos;

public class OnlineOrderItemDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string? ImageUrl { get; set; }
    public Unit Unit { get; set; }
    public bool IsWeighed { get; set; }
    public bool IsMarked { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Quantity { get; set; }
    public decimal? PickedQuantity { get; set; }
    public decimal LineTotal { get; set; }
    public bool IsRemoved { get; set; }
    public Guid? ReplacesItemId { get; set; }

    /// <summary>Filialdagi jami qoldiq (rezerv ichida).</summary>
    public decimal StockQuantity { get; set; }

    /// <summary>Skanerlangan markirovka kodlari (markirovkali qatorda soni = butun miqdor).</summary>
    public List<string> MarkingCodes { get; set; } = [];
}

public class OnlineOrderDto
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public Guid BranchId { get; set; }
    public string? BranchName { get; set; }
    public OnlineOrderStatus Status { get; set; }

    /// <summary>Qayerdan kelgan: MobileApp yoki Telegram.</summary>
    public OrderChannel Channel { get; set; }
    public FulfillmentType FulfillmentType { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public OrderPaymentStatus PaymentStatus { get; set; }

    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }

    public string? AddressLine { get; set; }
    public string? Entrance { get; set; }
    public string? Floor { get; set; }
    public string? Apartment { get; set; }
    public string? Intercom { get; set; }
    public string? Landmark { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public DateTime? ScheduledFor { get; set; }
    public bool Contactless { get; set; }
    public string? Comment { get; set; }
    public OutOfStockPolicy OutOfStockPolicy { get; set; }

    public decimal ItemsTotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal TotalAmount { get; set; }

    public string? TransferProofUrl { get; set; }
    public DateTime? PaymentConfirmedAt { get; set; }
    public Guid? SaleId { get; set; }
    public string? ReceiptNumber { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? ReadyAt { get; set; }
    public DateTime? DispatchedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public DateTime? PickingStartedAt { get; set; }
    public string? CourierName { get; set; }
    public string? CourierPhone { get; set; }
    public Guid? CourierUserId { get; set; }
    public decimal? CourierCashCollected { get; set; }
    public DateTime? CourierCashHandedOverAt { get; set; }
    public string? PromoCode { get; set; }
    public decimal PromoDiscount { get; set; }
    public decimal BonusUsed { get; set; }
    public PaymentProvider? OnlinePaymentProvider { get; set; }

    /// <summary>Mijoz bahosi (1–5), izoh, teglar va vaqti.</summary>
    public int? Rating { get; set; }
    public string? RatingComment { get; set; }
    public List<string> RatingTags { get; set; } = [];
    public DateTime? RatedAt { get; set; }

    public List<OnlineOrderItemDto> Items { get; set; } = [];

    // ---- Bosqich 10 ----

    /// <summary>Yopiq do'konga berilgan "imkon qadar tez" (ScheduledFor = ochilish vaqti).</summary>
    public bool IsPreorder { get; set; }
    public DateTime? PreorderNotifiedAt { get; set; }

    /// <summary>Eshik oldida rad etilgan qatorlar va ular do'konga qaytgan vaqt.</summary>
    public List<OnlineOrderRejectedItemDto> RejectedItems { get; set; } = [];
    public DateTime? RejectedReturnedAt { get; set; }

    /// <summary>Kuryer taklifi: None | Pending | Accepted | NoCourier.</summary>
    public CourierOfferStatus CourierOfferStatus { get; set; }
    public DateTime? CourierAcceptedAt { get; set; }

    /// <summary>Takliflar tarixi (faqat tafsilotda, GET /{id}).</summary>
    public List<Courier.CourierOfferHistoryDto>? CourierOffers { get; set; }

    public static OnlineOrderDto FromEntity(OnlineOrder o, IReadOnlyDictionary<Guid, decimal>? stock = null) => new()
    {
        IsPreorder = o.IsPreorder,
        PreorderNotifiedAt = o.PreorderNotifiedAt,
        RejectedItems = o.Items.Where(i => i.RejectedQuantity > 0).OrderBy(i => i.CreatedAt)
            .Select(i => new OnlineOrderRejectedItemDto
            {
                ItemId = i.Id,
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.RejectedQuantity,
                Reason = i.RejectReason
            }).ToList(),
        RejectedReturnedAt = o.RejectedReturnedAt,
        CourierOfferStatus = o.CourierOfferStatus,
        CourierAcceptedAt = o.CourierAcceptedAt,
        Id = o.Id,
        Number = o.Number,
        BranchId = o.BranchId,
        BranchName = o.Branch?.Name,
        Status = o.Status,
        Channel = o.Channel,
        FulfillmentType = o.FulfillmentType,
        PaymentMethod = o.PaymentMethod,
        PaymentStatus = o.PaymentStatus,
        CustomerName = o.CustomerName,
        CustomerPhone = o.CustomerPhone,
        CustomerId = o.CustomerId,
        AddressLine = o.AddressLine,
        Entrance = o.Entrance,
        Floor = o.Floor,
        Apartment = o.Apartment,
        Intercom = o.Intercom,
        Landmark = o.Landmark,
        Latitude = o.Latitude,
        Longitude = o.Longitude,
        ScheduledFor = o.ScheduledFor,
        Contactless = o.Contactless,
        Comment = o.Comment,
        OutOfStockPolicy = o.OutOfStockPolicy,
        ItemsTotal = o.ItemsTotal,
        DeliveryFee = o.DeliveryFee,
        TotalAmount = o.TotalAmount,
        TransferProofUrl = o.TransferProofUrl,
        PaymentConfirmedAt = o.PaymentConfirmedAt,
        SaleId = o.SaleId,
        ReceiptNumber = o.Sale?.ReceiptNumber,
        CreatedAt = o.CreatedAt,
        AcceptedAt = o.AcceptedAt,
        ReadyAt = o.ReadyAt,
        DispatchedAt = o.DispatchedAt,
        DeliveredAt = o.DeliveredAt,
        CancelledAt = o.CancelledAt,
        CancelReason = o.CancelReason,
        PickingStartedAt = o.PickingStartedAt,
        CourierName = o.CourierName,
        CourierPhone = o.CourierPhone,
        CourierUserId = o.CourierUserId,
        CourierCashCollected = o.CourierCashCollected,
        CourierCashHandedOverAt = o.CourierCashHandedOverAt,
        PromoCode = o.PromoCode,
        PromoDiscount = o.PromoDiscount,
        BonusUsed = o.BonusUsed,
        OnlinePaymentProvider = o.OnlinePaymentProvider,
        Rating = o.Rating,
        RatingComment = o.RatingComment,
        RatingTags = OnlineOrderRating.SplitTags(o.RatingTags),
        RatedAt = o.RatedAt,
        Items =o.Items.OrderBy(i => i.CreatedAt).Select(i => new OnlineOrderItemDto
        {
            Id = i.Id,
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            Barcode = i.Product?.Barcode,
            ImageUrl = i.Product?.ImageUrl,
            Unit = i.Product?.Unit ?? Unit.Piece,
            IsWeighed = i.Product?.IsWeighed ?? false,
            IsMarked = i.Product?.IsMarked ?? false,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity,
            PickedQuantity = i.PickedQuantity,
            LineTotal = i.LineTotal,
            IsRemoved = i.IsRemoved,
            ReplacesItemId = i.ReplacesItemId,
            StockQuantity = stock is not null && stock.TryGetValue(i.ProductId, out var q) ? q : 0,
            MarkingCodes = i.MarkingCodes.ToList()
        }).ToList()
    };
}

/// <summary>Eshik oldida rad etilgan qator.</summary>
public class OnlineOrderRejectedItemDto
{
    public Guid ItemId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string? Reason { get; set; }
}

/// <summary>GET /api/online-orders/ratings javobi.</summary>
public class OnlineOrderRatingsDto
{
    public decimal Average { get; set; }
    public int Count { get; set; }

    /// <summary>{ "1": n, ... "5": n }.</summary>
    public Dictionary<int, int> Distribution { get; set; } = new();

    public Dictionary<string, int> TagCounts { get; set; } = new();
    public List<OnlineOrderRatingItemDto> Items { get; set; } = [];
}

public class OnlineOrderRatingItemDto
{
    public Guid OrderId { get; set; }
    public int Number { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public List<string> Tags { get; set; } = [];
    public DateTime RatedAt { get; set; }
    public string CustomerName { get; set; } = string.Empty;
}

public class RejectOnlineOrderRequest
{
    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>Do'kon tomonidan bekor qilish (Ready va undan keyin): savdo qaytariladi.</summary>
public class CancelOnlineOrderRequest
{
    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// Kuryerga berish: courierUserId berilsa ism/telefon foydalanuvchidan olinadi (kuryer ilovasida ko'rinadi);
/// aks holda ism/telefon qo'lda (ixtiyoriy, mijozga ko'rsatiladi).
/// </summary>
public class DispatchOnlineOrderRequest
{
    public Guid? CourierUserId { get; set; }

    [MaxLength(100)]
    public string? CourierName { get; set; }

    [MaxLength(20)]
    public string? CourierPhone { get; set; }
}

/// <summary>GET /api/online-orders/couriers elementi.</summary>
public class CourierListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public int ActiveOrders { get; set; }
}

/// <summary>GET /api/online-orders/courier-cash elementi — kuryerda turgan (topshirilmagan) naqd.</summary>
public class CourierCashItemDto
{
    public Guid OrderId { get; set; }
    public int Number { get; set; }
    public string? CourierName { get; set; }
    public decimal Amount { get; set; }
    public DateTime? DeliveredAt { get; set; }
}

/// <summary>Yig'ish paytidagi o'zgarishlar.</summary>
public class UpdatePickingRequest
{
    public List<PickItemChange> Items { get; set; } = [];

    /// <summary>Yangi qator (almashtirish yoki qo'shimcha).</summary>
    public List<PickItemAdd> Add { get; set; } = [];
}

public class PickItemChange
{
    public Guid ItemId { get; set; }

    /// <summary>Haqiqatda olingan miqdor (tarozi, kam bo'lsa). Null — so'ralgan miqdor.</summary>
    public decimal? PickedQuantity { get; set; }

    public bool IsRemoved { get; set; }

    /// <summary>
    /// Markirovka kodlari: berilsa — qatorning TO'LIQ ro'yxati (eskisini almashtiradi); null — o'zgarmaydi.
    /// Kerakli soni = Ceiling(PickedQuantity ?? Quantity); takror kod rad etiladi.
    /// </summary>
    public List<string>? MarkingCodes { get; set; }
}

public class PickItemAdd
{
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }

    /// <summary>Qaysi qatorni almashtiradi (u avtomatik olib tashlanadi).</summary>
    public Guid? ReplacesItemId { get; set; }
}

public class ReadyOnlineOrderRequest
{
    /// <summary>Kassa stantsiyasi ID (fiskal agent uchun) — oddiy savdodagi kabi.</summary>
    public string? TerminalId { get; set; }

    /// <summary>Fiskal chek chiqarilsinmi (standart — ha).</summary>
    public bool Fiscalize { get; set; } = true;
}
