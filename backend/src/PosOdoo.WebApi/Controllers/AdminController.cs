using PosOdoo.Application.Admin;
using PosOdoo.WebApi.Security;

namespace PosOdoo.WebApi.Controllers;

/// <summary>Panel de administración: lo que antes solo se hacía en Odoo. Solo para el rol Administrador.</summary>
public static class AdminController
{
    public static WebApplication UseAdminController(this WebApplication app)
    {
        var admin = app.MapGroup("/api/admin").WithTags("Administración").RequireAuthorization(PosClaims.ManagerPolicy);

        admin.MapGet("/users", async (UserAdminService service, CancellationToken ct) =>
                Results.Ok(await service.ListUsers(ct)))
            .WithSummary("Listar los usuarios internos de Odoo con su rol y su caja")
            .Produces<IReadOnlyList<AdminUserDto>>();

        admin.MapPost("/users", async (CreateUserRequest request, UserAdminService service, CancellationToken ct) =>
            {
                int id = await service.CreateUser(request, ct);
                return Results.Created($"/api/admin/users/{id}", new { id });
            })
            .WithSummary("Crear un usuario (cajero o administrador), con caja opcional")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        admin.MapPut("/users/{id:int}/role", async (int id, SetRoleRequest request, UserAdminService service, CancellationToken ct) =>
            {
                await service.SetRole(id, request, ct);
                return Results.NoContent();
            })
            .WithSummary("Cambiar el rol de un usuario (Cajero o Administrador)");

        admin.MapPut("/users/{id:int}/active", async (int id, SetActiveRequest request, UserAdminService service, CancellationToken ct) =>
            {
                await service.SetActive(id, request, ct);
                return Results.NoContent();
            })
            .WithSummary("Bloquear (archivar) o activar un usuario");

        admin.MapPut("/users/{id:int}/caja", async (int id, AssignCajaRequest request, UserAdminService service, CancellationToken ct) =>
            {
                await service.AssignCaja(id, request, ct);
                return Results.NoContent();
            })
            .WithSummary("Asignar un usuario a una caja (cajaId null = sin caja)");

        admin.MapGet("/cajas", async (UserAdminService service, CancellationToken ct) =>
                Results.Ok(await service.ListCajas(ct)))
            .WithSummary("Listar las cajas con sus cajeros")
            .Produces<IReadOnlyList<AdminCajaDto>>();
        return app;
    }
}
