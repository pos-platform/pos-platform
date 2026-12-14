using System.ComponentModel.DataAnnotations;

namespace PosCloud.Application.Features.Products.Dtos;

/// <summary>
/// Kiyim-kechak: bitta model uchun bir nechta o'lcham/rang variantini birdaniga yaratish.
/// Har bir variant alohida mahsulot bo'ladi (o'z qoldig'i va shtrix-kodi bilan), VariantGroupId umumiy.
/// </summary>
public class CreateProductVariantsRequest
{
    /// <summary>Mavjud modelga yangi variant qo'shish uchun. Null — yangi model.</summary>
    public Guid? VariantGroupId { get; set; }

    [Required, MinLength(2), MaxLength(200)]
    public string ModelName { get; set; } = string.Empty;

    [Required]
    public Guid CategoryId { get; set; }

    [Range(0, double.MaxValue)]
    public decimal CostPrice { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Price { get; set; }

    public string? ImageUrl { get; set; }

    /// <summary>Barcha rasmlar (birinchisi — asosiy). Berilsa ImageUrl o'rniga ishlatiladi.</summary>
    public List<string>? ImageUrls { get; set; }

    [MaxLength(1024)]
    public string? Description { get; set; }

    [MaxLength(200)]
    public string? Material { get; set; }

    public string? MxikCode { get; set; }
    public bool IsVat { get; set; } = true;
    public bool ShowOnline { get; set; } = true;
    public Guid? SupplierId { get; set; }
    public Guid? BranchId { get; set; }

    [Required, MinLength(1), MaxLength(200)]
    public List<ProductVariantInput> Variants { get; set; } = new();
}

public class ProductVariantInput
{
    [MaxLength(32)]
    public string? Size { get; set; }

    [MaxLength(50)]
    public string? Color { get; set; }

    /// <summary>Boshlang'ich qoldiq.</summary>
    [Range(0, double.MaxValue)]
    public decimal Quantity { get; set; }

    /// <summary>Variantga xos narx (masalan katta o'lcham qimmatroq). Null — model narxi.</summary>
    [Range(0, double.MaxValue)]
    public decimal? Price { get; set; }

    /// <summary>Bo'sh bo'lsa avtomatik ichki shtrix-kod yaratiladi (yorliq chop etish uchun).</summary>
    [MaxLength(64)]
    public string? Barcode { get; set; }
}

/// <summary>Model bo'yicha umumiy maydonlarni barcha variantlarga birdaniga qo'llash.</summary>
public class UpdateVariantGroupRequest
{
    [Required, MinLength(2), MaxLength(200)]
    public string ModelName { get; set; } = string.Empty;

    [Required]
    public Guid CategoryId { get; set; }

    /// <summary>Null — har variantning narxi o'zgarmaydi.</summary>
    [Range(0, double.MaxValue)]
    public decimal? Price { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? CostPrice { get; set; }

    public string? ImageUrl { get; set; }

    /// <summary>Barcha rasmlar (birinchisi — asosiy). Berilsa ImageUrl o'rniga ishlatiladi.</summary>
    public List<string>? ImageUrls { get; set; }

    [MaxLength(1024)]
    public string? Description { get; set; }

    [MaxLength(200)]
    public string? Material { get; set; }

    public bool? ShowOnline { get; set; }
}
