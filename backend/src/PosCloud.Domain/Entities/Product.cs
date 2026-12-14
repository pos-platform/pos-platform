using PosCloud.Domain.Common;
using PosCloud.Domain.Enums;

namespace PosCloud.Domain.Entities;

public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Mahsulot turi. Restoran rejimida Dish (ovqat) sotuvda ombordan ayirilmaydi;
    /// Good (tovar/xom-ashyo) faqat KitchenIssue orqali kamayadi. Do'kon rejimida hamma Good.
    /// </summary>
    public ProductType ProductType { get; set; } = ProductType.Good;

    /// <summary>Tayyorlash vaqti (daqiqa) — ovqat uchun ixtiyoriy.</summary>
    public int? PrepMinutes { get; set; }

    /// <summary>Ovqat retsepti (DishIngredient) — ProductType=Dish bo'lganda tovar tarkibi.</summary>
    public ICollection<DishIngredient> Ingredients { get; set; } = new List<DishIngredient>();

    /// <summary>
    /// MXIK kodi — O'zbekiston soliq tizimi (FDS) uchun majburiy
    /// mahsulot/xizmat identifikatsiya kodi.
    /// </summary>
    public string MxikCode { get; set; } = string.Empty;

    /// <summary>
    /// Avtomatik topilgan TAXMINIY MXIK — faqat taklif, chekka yozilmaydi (chekka faqat MxikCode).
    /// Odam formada tekshirib MxikCode'ga qo'llaydi; to'g'ri MxikCode saqlansa tozalanadi.
    /// </summary>
    public string? MxikSuggestion { get; set; }

    /// <summary>Taklif qayerdan olingan (masalan "tasnif", "brend").</summary>
    public string? MxikSuggestionSource { get; set; }

    /// <summary>Shtrix-kod / kod tovara (ixtiyoriy).</summary>
    public string? Barcode { get; set; }

    /// <summary>Tavsif (ixtiyoriy).</summary>
    public string? Description { get; set; }

    /// <summary>QQS (НДС) bilanmi.</summary>
    public bool IsVat { get; set; } = true;

    /// <summary>Markirovka (маркировка) qilinadimi.</summary>
    public bool IsMarked { get; set; }

    /// <summary>Markirovka kodi (Код маркировки) — markirovkali tovar uchun KMK/DataMatrix kodi (ixtiyoriy).</summary>
    public string? MarkingCode { get; set; }

    /// <summary>Qadoqdagi kod (Код на упаковке) — agregatsiyalangan qadoq kodi (ixtiyoriy).</summary>
    public string? PackageCode { get; set; }

    /// <summary>
    /// Komitent STIR (9 xona) yoki JSHSHIR (14 xona) — tovar komissiya asosida sotilsa (ixtiyoriy).
    /// Fiskal chekda tovar ostida chiqadi va OFD ga CommissionInfo sifatida uzatiladi (VMQ-943, 14-band).
    /// </summary>
    public string? CommitentTin { get; set; }

    /// <summary>Yetkazib beruvchi (ixtiyoriy).</summary>
    public Guid? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    /// <summary>Olingan narx (tannarx).</summary>
    public decimal CostPrice { get; set; }

    /// <summary>Sotish narxi.</summary>
    public decimal Price { get; set; }

    /// <summary>Mahsulot rasmi manzili (ixtiyoriy).</summary>
    public string? ImageUrl { get; set; }

    /// <summary>Qo'shimcha rasmlar (asosiy rasmdan tashqari), "\n" bilan ajratilgan.</summary>
    public string? GalleryUrls { get; set; }

    /// <summary>GalleryUrls → ro'yxat.</summary>
    public static List<string> SplitGallery(string? s) =>
        string.IsNullOrWhiteSpace(s) ? new List<string>() : s.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    /// <summary>Mobil ilovada ko'rinsinmi.</summary>
    public bool ShowOnline { get; set; } = true;

    /// <summary>Kassada ro'yxat boshiga qadab qo'yilganmi.</summary>
    public bool IsPinned { get; set; }

    public Unit Unit { get; set; } = Unit.Piece;

    /// <summary>Tarozida tortib sotiladigan mahsulotmi.</summary>
    public bool IsWeighed { get; set; }

    /// <summary>Tarozi uchun PLU raqami (ixtiyoriy).</summary>
    public int? PluNumber { get; set; }

    /// <summary>Idish/qadoq vazni — tortishda ayriladi (ixtiyoriy).</summary>
    public decimal? Tare { get; set; }

    public Guid CategoryId { get; set; }

    public Category? Category { get; set; }

    /// <summary>Mahsulot tegishli do'kon (ixtiyoriy). null = barcha do'konlar uchun umumiy.</summary>
    public Guid? BranchId { get; set; }

    public Branch? Branch { get; set; }

    // ---- Kiyim-kechak variantlari ----
    // Har bir o'lcham/rang alohida Product (o'z qoldig'i, shtrix-kodi, narxi) — kassa, ombor va chek
    // o'zgarishsiz ishlaydi. Bir modelning variantlari VariantGroupId orqali bog'lanadi.

    /// <summary>Model (variantlar guruhi) identifikatori. Null — oddiy mahsulot.</summary>
    public Guid? VariantGroupId { get; set; }

    /// <summary>Model nomi (o'lcham/rangsiz), masalan "Ko'ylak Bella". Online katalogda shu ko'rinadi.</summary>
    public string? ModelName { get; set; }

    /// <summary>O'lcham: "92", "2-3 yosh", "S" va h.k.</summary>
    public string? Size { get; set; }

    /// <summary>Rang: "Pushti", "Oq" va h.k.</summary>
    public string? Color { get; set; }

    /// <summary>Mato / tarkib (ixtiyoriy), masalan "100% paxta".</summary>
    public string? Material { get; set; }

    /// <summary>Filiallar bo'yicha qoldiqlar (BranchStock).</summary>
    public ICollection<BranchStock> Stocks { get; set; } = new List<BranchStock>();
}
