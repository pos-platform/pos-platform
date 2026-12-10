namespace PosCloud.Domain.Enums;

/// <summary>
/// Do'kon yo'nalishi (tashkilot yaratilayotganda tanlanadi). Mahsulot qo'shish formasi va
/// online katalog shunga qarab o'zgaradi: kiyim-kechakda o'lcham/rang variantlari ishlatiladi.
/// </summary>
public enum StoreCategory
{
    /// <summary>Oziq-ovqat / umumiy chakana savdo (klassik forma).</summary>
    Grocery = 0,

    /// <summary>Kiyim-kechak: model + o'lcham/rang variantlari.</summary>
    Clothing = 1
}
