namespace PosOdoo.Application.UseCases.SearchProducts;

/// <summary>RF-01, RF-02: consulta y búsqueda de productos vendibles en el POS.</summary>
internal class SearchProductsInteractor(IPosErpGateway gateway, ISearchProductsOutputPort outputPort)
    : ISearchProductsInputPort
{
    const int MaxResults = 50;

    public async Task Handle(string? search, CancellationToken ct = default)
    {
        string? term = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (term is { Length: > 60 })
            throw new ValidationException("search", "El texto de búsqueda admite como máximo 60 caracteres.");

        var products = await gateway.SearchProducts(term, MaxResults, ct);
        await outputPort.Handle(products.Where(p => p.IsSellableInPos));
    }
}
