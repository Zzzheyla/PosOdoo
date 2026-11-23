using System.Text.RegularExpressions;

namespace PosOdoo.Application.UseCases.SearchProducts;

/// <summary>RF-01, RF-02: consulta y búsqueda de productos vendibles en el POS, con un filtro por cada campo y por categoría.</summary>
internal partial class SearchProductsInteractor(IPosErpGateway gateway, ISearchProductsOutputPort outputPort)
    : ISearchProductsInputPort
{
    public const int MaxResults = 50;
    public const int MaxNameLength = 60;
    public const int MaxCodeLength = 10;
    public const int MaxBarcodeLength = 20;

    [GeneratedRegex(@"^[\p{L}0-9 ]+$")] private static partial Regex NameChars();
    [GeneratedRegex(@"^[A-Za-z0-9/_-]+$")] private static partial Regex CodeChars();
    [GeneratedRegex(@"^[A-Za-z0-9/_-]+$")] private static partial Regex BarcodeChars();

    public async Task Handle(string? name, string? code, string? barcode, int? categoryId = null, CancellationToken ct = default)
    {
        string? n = Clean(name, "name", "El nombre", MaxNameLength, NameChars(), "letras, números y espacios");
        string? c = Clean(code, "code", "El código", MaxCodeLength, CodeChars(), "letras, números y / _ -");
        string? b = Clean(barcode, "barcode", "El código de barras", MaxBarcodeLength, BarcodeChars(), "letras, números y / _ -");
        if (categoryId is <= 0)
            throw new ValidationException("categoryId", "La categoría indicada no es válida.");

        var products = await gateway.SearchProducts(new ProductQuery(n, c, b, categoryId), MaxResults, ct);
        await outputPort.Handle(products.Where(p => p.IsSellableInPos));
    }

    static string? Clean(string? value, string field, string label, int max, Regex allowed, string allowedText)
    {
        string? term = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (term is null) return null;
        if (term.Length > max)
            throw new ValidationException(field, $"{label} admite como máximo {max} caracteres.");
        if (!allowed.IsMatch(term))
            throw new ValidationException(field, $"{label} solo admite {allowedText}.");
        return term;
    }
}
