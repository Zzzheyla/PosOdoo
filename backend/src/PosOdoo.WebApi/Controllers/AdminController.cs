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

        admin.MapPut("/users/{id:int}", async (int id, UpdateUserRequest request, UserAdminService service, CancellationToken ct) =>
            {
                await service.UpdateUser(id, request, ct);
                return Results.NoContent();
            })
            .WithSummary("Editar el nombre de un usuario y, si se indica, cambiarle la contraseña");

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

        admin.MapPost("/cajas", async (CreateCajaRequest request, UserAdminService service, CancellationToken ct) =>
            {
                int id = await service.CreateCaja(request, ct);
                return Results.Created($"/api/admin/cajas/{id}", new { id });
            })
            .WithSummary("Crear una caja (con efectivo propio y sesión abierta)")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        admin.MapPost("/cajas/{id:int}/close", async (int id, UserAdminService service, CancellationToken ct) =>
            {
                await service.CloseCaja(id, ct);
                return Results.NoContent();
            })
            .WithSummary("Cerrar la sesión de una caja (sus ventas pasan a Contabilizada)")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        admin.MapPost("/cajas/{id:int}/open", async (int id, UserAdminService service, CancellationToken ct) =>
            {
                await service.OpenCaja(id, ct);
                return Results.NoContent();
            })
            .WithSummary("Abrir una sesión nueva en una caja cerrada")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        admin.MapDelete("/cajas/{id:int}", async (int id, UserAdminService service, CancellationToken ct) =>
            {
                await service.DeleteCaja(id, ct);
                return Results.NoContent();
            })
            .WithSummary("Eliminar una caja sin cajeros (cierra su sesión y la archiva)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        admin.MapGet("/cajas", async (UserAdminService service, CancellationToken ct) =>
                Results.Ok(await service.ListCajas(ct)))
            .WithSummary("Listar las cajas con sus cajeros")
            .Produces<IReadOnlyList<AdminCajaDto>>();

        admin.MapGet("/products", async (string? text, ProductAdminService service, CancellationToken ct) =>
                Results.Ok(await service.Search(text, ct)))
            .WithSummary("Buscar productos por nombre o código (mínimo 2 caracteres)")
            .Produces<IReadOnlyList<AdminProductDto>>();

        admin.MapPost("/products", async (CreateProductRequest request, ProductAdminService service, CancellationToken ct) =>
            {
                int id = await service.Create(request, ct);
                return Results.Created($"/api/admin/products/{id}", new { id });
            })
            .WithSummary("Crear un producto vendible en el POS, con IVA y stock inicial opcional")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        admin.MapPut("/products/{id:int}", async (int id, UpdateProductRequest request, ProductAdminService service, CancellationToken ct) =>
                Results.Ok(await service.Update(id, request, ct)))
            .WithSummary("Editar nombre, código, código de barras, precio y categoría de un producto")
            .Produces<AdminProductDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        admin.MapDelete("/products/{id:int}", async (int id, ProductAdminService service, CancellationToken ct) =>
            {
                await service.Delete(id, ct);
                return Results.NoContent();
            })
            .WithSummary("Eliminar un producto (se retira de la venta y se archiva; las ventas hechas se conservan)")
            .ProducesProblem(StatusCodes.Status404NotFound);

        admin.MapPut("/products/{id:int}/stock", async (int id, SetStockRequest request, ProductAdminService service, CancellationToken ct) =>
                Results.Ok(await service.SetStock(id, request, ct)))
            .WithSummary("Dejar el stock de un producto en una cantidad (ajuste de inventario)")
            .Produces<AdminProductDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }
}
