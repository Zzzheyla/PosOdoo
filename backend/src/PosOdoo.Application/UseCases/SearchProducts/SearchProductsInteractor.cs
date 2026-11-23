namespace PosOdoo.Application.UseCases.SearchProducts;

/// <summary>RF-01, RF-02: consulta y búsqueda de productos vendibles en el POS, con filtro por categoría.</summary>
internal class SearchProductsInteractor(IPosErpGateway gateway, ISearchProductsOutputPort outputPort)
    : ISearchProductsInputPort
{
    public const int MaxResults = 50;
    public const int MaxSearchLength = 60;

    public async Task Handle(string? search, int? categoryId = null, CancellationToken ct = default)
    {
        string? term = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (term is { Length: > MaxSearchLength })
            throw new ValidationException("search", $"El texto de búsqueda admite como máximo {MaxSearchLength} caracteres.");
        if (categoryId is <= 0)
            throw new ValidationException("categoryId", "La categoría indicada no es válida.");

        var products = await gateway.SearchProducts(new ProductQuery(term, categoryId), MaxResults, ct);
        await outputPort.Handle(products.Where(p => p.IsSellableInPos));
    }
}
