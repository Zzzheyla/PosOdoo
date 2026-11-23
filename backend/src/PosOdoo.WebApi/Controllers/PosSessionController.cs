using PosOdoo.Application.UseCases.GetActiveSession;

namespace PosOdoo.WebApi.Controllers;

public static class PosSessionController
{
    public static WebApplication UsePosSessionController(this WebApplication app)
    {
        app.MapGet("/api/pos/sessions/active", async (
            IGetActiveSessionInputPort inputPort, IGetActiveSessionOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(ct);
            return Results.Ok(presenter.Session);
        })
        .WithTags("Sesión POS").RequireAuthorization()
        .WithSummary("Consultar la caja abierta y sus métodos de pago (RF-10)")
        .Produces<PosSessionDto>()
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        return app;
    }
}
