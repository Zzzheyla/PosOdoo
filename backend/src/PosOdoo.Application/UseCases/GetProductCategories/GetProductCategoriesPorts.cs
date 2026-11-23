namespace PosOdoo.Application.UseCases.GetProductCategories;

public interface IGetProductCategoriesInputPort
{
    Task Handle(CancellationToken ct = default);
}

public interface IGetProductCategoriesOutputPort
{
    IReadOnlyList<ProductCategoryDto> Categories { get; }
    Task Handle(IEnumerable<PosCategoryInfo> categories);
}

/// <summary>Categorías del Punto de venta definidas en Odoo: el frontend las muestra como filtro segmentado.</summary>
internal class GetProductCategoriesInteractor(IPosErpGateway gateway, IGetProductCategoriesOutputPort outputPort)
    : IGetProductCategoriesInputPort
{
    public async Task Handle(CancellationToken ct = default) =>
        await outputPort.Handle(await gateway.GetPosCategories(ct));
}
