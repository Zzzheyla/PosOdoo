namespace PosOdoo.Application.UseCases.SearchProducts;

public interface ISearchProductsInputPort
{
    Task Handle(string? search, CancellationToken ct = default);
}

public interface ISearchProductsOutputPort
{
    IReadOnlyList<ProductDto> Products { get; }
    Task Handle(IEnumerable<CatalogProduct> products);
}
