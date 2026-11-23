namespace PosOdoo.Application.UseCases.GetSaleDetail;

public interface IGetSaleDetailInputPort
{
    Task Handle(int id, CancellationToken ct = default);
}

public interface IGetSaleDetailOutputPort
{
    SaleDetailDto? Detail { get; }
    Task Handle(ErpSaleDetail detail);
}

/// <summary>RF-14: detalle de una venta. Un cajero solo puede ver las ventas que él registró.</summary>
internal class GetSaleDetailInteractor(IPosErpGateway gateway, ICurrentUser currentUser, IGetSaleDetailOutputPort outputPort)
    : IGetSaleDetailInputPort
{
    public async Task Handle(int id, CancellationToken ct = default) =>
        await outputPort.Handle(await SaleAccess.Load(gateway, currentUser, id, ct));
}
