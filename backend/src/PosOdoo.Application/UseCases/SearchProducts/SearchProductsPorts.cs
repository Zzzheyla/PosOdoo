namespace PosOdoo.Application.UseCases.SearchProducts;

public interface ISearchProductsInputPort
{
    /// <param name="categoryId">Categoría del POS (filtro segmentado). null = todas.</param>
    Task Handle(string? name, string? code, string? barcode, int? categoryId = null, CancellationToken ct = default);
}

public interface ISearchProductsOutputPort
{
    IReadOnlyList<ProductDto> Products { get; }
    Task Handle(IEnumerable<CatalogProduct> products);
}
