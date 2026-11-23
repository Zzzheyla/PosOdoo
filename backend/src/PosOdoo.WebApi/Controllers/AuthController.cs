using PosOdoo.Application.UseCases.Login;
using PosOdoo.WebApi.Presenters;
using PosOdoo.WebApi.Security;

namespace PosOdoo.WebApi.Controllers;

public static class AuthController
{
    public static WebApplication UseAuthController(this WebApplication app)
    {
        app.MapPost("/api/auth/login", async (LoginDto login, ILoginInputPort inputPort, LoginPresenter presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(login, ct);
            return Results.Ok(presenter.Token);
        })
        .WithTags("Auth").AllowAnonymous()
        .WithSummary("Iniciar sesión con una cuenta de Odoo")
        .WithDescription("Valida correo y contraseña contra Odoo y lee el rol del Punto de venta " +
                         "(Usuario = Cajero, Administrador = Administrador). Devuelve un JWT para las demás rutas.")
        .Produces<TokenDto>()
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);
        return app;
    }
}
