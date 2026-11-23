using PosOdoo.Application.UseCases.GetCashiers;
using PosOdoo.WebApi.Security;

namespace PosOdoo.WebApi.Controllers;

public static class CashiersController
{
    public static WebApplication UseCashiersController(this WebApplication app)
    {
        app.MapGet("/api/cashiers", async (IGetCashiersInputPort inputPort, IGetCashiersOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(ct);
            return Results.Ok(presenter.Cashiers);
        })
        .WithTags("Usuarios").RequireAuthorization(PosClaims.ManagerPolicy)
        .WithSummary("Listar los usuarios del POS (solo administrador)")
        .WithDescription("Cuentas de Odoo con rol de Punto de venta. Las crea y desactiva el administrador en Odoo.")
        .Produces<IReadOnlyList<CashierDto>>()
        .ProducesProblem(StatusCodes.Status403Forbidden);
        return app;
    }
}
