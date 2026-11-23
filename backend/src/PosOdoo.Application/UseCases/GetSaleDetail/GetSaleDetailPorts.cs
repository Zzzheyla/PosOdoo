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
    public async Task Handle(int id, CancellationToken ct = default)
    {
        if (id <= 0)
            throw new ValidationException("id", "El identificador de la venta no es válido.");

        var detail = await gateway.GetSaleDetail(id, ct)
            ?? throw new NotFoundException($"No existe la venta con id {id} en Odoo.");

        if (!currentUser.IsManager && detail.Header.CashierUserId != currentUser.UserId)
            throw new ForbiddenException("Solo puede consultar las ventas que usted registró.");

        await outputPort.Handle(detail);
    }
}
