using System.Globalization;
using System.Text.Json;

namespace PosOdoo.Infrastructure.Odoo;

/// <summary>Lectura tolerante de los valores que devuelve Odoo (false en vez de null, many2one como [id, nombre]).</summary>
internal static class JsonElementExtensions
{
    public static int GetInt(this JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;

    public static decimal GetDecimal(this JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : 0m;

    public static decimal? GetNullableDecimal(this JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : null;

    public static bool GetBool(this JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    public static string? GetText(this JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public static IReadOnlyList<int> GetIds(this JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array
            ? v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Number).Select(x => x.GetInt32()).ToList()
            : [];

    /// <summary>Many2one: [id, "nombre"] o false.</summary>
    public static (int Id, string Name) GetMany2One(this JsonElement e, string name)
    {
        if (e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() == 2)
            return (v[0].GetInt32(), v[1].GetString() ?? "");
        return (0, "");
    }

    /// <summary>Fechas de Odoo: "2026-11-09 07:28:00" en UTC.</summary>
    public static DateTime GetUtcDate(this JsonElement e, string name)
    {
        string? text = e.GetText(name);
        return text is not null && DateTime.TryParseExact(text, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date)
            ? date
            : DateTime.MinValue;
    }
}
