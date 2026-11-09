using PosOdoo.WebApi.Security;

namespace PosOdoo.WebApi.Controllers;

public static class AuthController
{
    public static WebApplication UseAuthController(this WebApplication app)
    {
        app.MapPost("/api/auth/login", (LoginDto login, OperatorAuthenticator authenticator) =>
        {
            var token = authenticator.Authenticate(login.UserName, login.Password);
            return token is null
                ? Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                    title: "Credenciales inválidas", detail: "Usuario o contraseña incorrectos.")
                : Results.Ok(token);
        }).WithTags("Auth").AllowAnonymous();
        return app;
    }
}
