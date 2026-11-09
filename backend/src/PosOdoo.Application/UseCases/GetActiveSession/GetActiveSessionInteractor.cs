namespace PosOdoo.Application.UseCases.GetActiveSession;

internal class GetActiveSessionInteractor(IPosErpGateway gateway, IGetActiveSessionOutputPort outputPort)
    : IGetActiveSessionInputPort
{
    public async Task Handle(CancellationToken ct = default)
    {
        var session = await gateway.GetActiveSession(ct);
        if (session is null || !session.IsOpened)
            throw new PosSessionUnavailableException(
                "No hay una sesión de punto de venta abierta en Odoo. Abra la caja antes de vender.");
        await outputPort.Handle(session);
    }
}
