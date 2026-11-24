using PosOdoo.Application.Admin;

namespace PosOdoo.WebApi.Controllers;

/// <summary>Mi perfil: cualquier usuario autenticado (cajero o administrador) edita su propia cuenta.</summary>
public static class ProfileController
{
    public static WebApplication UseProfileController(this WebApplication app)
    {
        var group = app.MapGroup("/api/profile").WithTags("Mi perfil").RequireAuthorization();

        group.MapGet("", async (ProfileService service, CancellationToken ct) => Results.Ok(await service.Get(ct)))
            .WithSummary("Nombre y correo de la cuenta actual")
            .Produces<ProfileDto>();

        group.MapPut("", async (UpdateProfileRequest request, ProfileService service, CancellationToken ct) =>
            {
                await service.Update(request, ct);
                return Results.NoContent();
            })
            .WithSummary("Cambiar mi nombre, mi correo y/o mi contraseña (exige la contraseña actual)")
            .ProducesProblem(StatusCodes.Status400BadRequest);
        return app;
    }
}
