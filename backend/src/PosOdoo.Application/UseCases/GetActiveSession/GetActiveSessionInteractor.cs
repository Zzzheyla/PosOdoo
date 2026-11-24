namespace PosOdoo.Application.UseCases.GetActiveSession;

internal class GetActiveSessionInteractor(ActiveSessionFinder finder, IGetActiveSessionOutputPort outputPort)
    : IGetActiveSessionInputPort
{
    public async Task Handle(CancellationToken ct = default) =>
        await outputPort.Handle(await finder.Find("Abra la caja en Odoo antes de vender.", ct));
}
