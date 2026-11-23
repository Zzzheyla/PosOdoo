namespace PosOdoo.Application.UseCases.GetProductStock;

public interface IGetProductStockInputPort
{
    Task Handle(IReadOnlyList<int>? ids, CancellationToken ct = default);
}

public interface IGetProductStockOutputPort
{
    IReadOnlyList<ProductStockDto> Stock { get; }
    Task Handle(IEnumerable<ProductStock> stock);
}

/// <summary>
/// Stock actual de unos pocos productos (los que el cajero tiene a la vista o en el carrito). Es una consulta liviana
/// que el frontend repite cada pocos segundos para reflejar cambios hechos en Odoo sin recargar el catálogo.
/// </summary>
internal class GetProductStockInteractor(IPosErpGateway gateway, IGetProductStockOutputPort outputPort)
    : IGetProductStockInputPort
{
    public const int MaxIds = 100;

    public async Task Handle(IReadOnlyList<int>? ids, CancellationToken ct = default)
    {
        if (ids is null || ids.Count == 0)
            throw new ValidationException("ids", "Indique al menos un producto.");
        if (ids.Count > MaxIds)
            throw new ValidationException("ids", $"Se pueden consultar como máximo {MaxIds} productos a la vez.");
        if (ids.Any(id => id <= 0))
            throw new ValidationException("ids", "Los identificadores de producto deben ser números positivos.");

        await outputPort.Handle(await gateway.GetProductStock(ids.Distinct().ToList(), ct));
    }
}
