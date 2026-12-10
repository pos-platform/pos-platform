using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PosCloud.Application.Features.Telegram;

/// <summary>
/// Telegram Mini App ma'lumotlarini tekshirish (initData va requestContact javobi bir xil usulda imzolanadi):
/// secret = HMAC_SHA256(key: "WebAppData", data: botToken); hash = hex(HMAC_SHA256(secret, data_check_string)).
/// data_check_string — "hash"dan boshqa barcha maydonlar, kalit bo'yicha saralangan, "key=value" va "\n" bilan.
/// </summary>
public static class TelegramWebAppAuth
{
    /// <summary>Imzo to'g'ri va muddati o'tmagan bo'lsa — maydonlar lug'ati, aks holda null.</summary>
    public static IReadOnlyDictionary<string, string>? Validate(string? raw, string botToken, TimeSpan maxAge, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(raw) || string.IsNullOrWhiteSpace(botToken)) return null;

        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in raw.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = part.IndexOf('=');
            if (eq <= 0) continue;
            var key = Uri.UnescapeDataString(part[..eq]);
            var value = Uri.UnescapeDataString(part[(eq + 1)..]);
            fields[key] = value;
        }

        if (!fields.TryGetValue("hash", out var hash) || hash.Length != 64) return null;

        var dataCheck = string.Join('\n', fields
            .Where(kv => kv.Key != "hash")
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => $"{kv.Key}={kv.Value}"));

        var secret = HMACSHA256.HashData(Encoding.UTF8.GetBytes("WebAppData"), Encoding.UTF8.GetBytes(botToken.Trim()));
        var expected = HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(dataCheck));

        byte[] actual;
        try { actual = Convert.FromHexString(hash); }
        catch (FormatException) { return null; }
        if (!CryptographicOperations.FixedTimeEquals(expected, actual)) return null;

        if (!fields.TryGetValue("auth_date", out var authDateRaw) || !long.TryParse(authDateRaw, out var authDate))
            return null;
        var issued = DateTimeOffset.FromUnixTimeSeconds(authDate).UtcDateTime;
        if (utcNow - issued > maxAge || issued - utcNow > TimeSpan.FromMinutes(5)) return null;

        return fields;
    }

    /// <summary>initData'dagi "user" JSON'i.</summary>
    public static TelegramWebAppUser? ParseUser(IReadOnlyDictionary<string, string> fields)
    {
        if (!fields.TryGetValue("user", out var json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var id = root.TryGetProperty("id", out var idEl) ? idEl.GetInt64() : 0;
            if (id == 0) return null;
            return new TelegramWebAppUser(id, Str(root, "first_name"), Str(root, "last_name"), Str(root, "username"),
                Str(root, "language_code"));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>requestContact javobidagi "contact" JSON'i: telefon va egasining user_id'si.</summary>
    public static (string Phone, long UserId)? ParseContact(IReadOnlyDictionary<string, string> fields)
    {
        if (!fields.TryGetValue("contact", out var json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var phone = Str(root, "phone_number");
            var userId = root.TryGetProperty("user_id", out var u) ? u.GetInt64() : 0;
            if (string.IsNullOrWhiteSpace(phone) || userId == 0) return null;
            return (phone, userId);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Str(JsonElement el, string name) =>
        el.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}

public sealed record TelegramWebAppUser(long Id, string? FirstName, string? LastName, string? Username, string? LanguageCode);
