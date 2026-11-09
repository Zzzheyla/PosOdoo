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
        }).WithTags("Sesión POS").RequireAuthorization();
        return app;
    }
}
