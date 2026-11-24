using PosOdoo.Application.UseCases.PendingSales;

namespace PosOdoo.WebApi.Controllers;

/// <summary>Ventas guardadas sin cobrar: se guardan, se cobran o se cancelan (solo en borrador).</summary>
public static class PendingSalesController
{
    public static WebApplication UsePendingSalesController(this WebApplication app)
    {
        app.MapPost("/api/sales/quote", async (QuoteRequest request, ISaleQuoteService service, CancellationToken ct) =>
                Results.Ok(await service.Quote(request, ct)))
            .RequireAuthorization().WithTags("Ventas")
            .WithSummary("Cotizar una venta: totales y descuento exactos, con las mismas políticas del cobro")
            .Produces<QuoteDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        app.MapPost("/api/sales/{id:int}/invoice", async (int id, PosOdoo.Application.UseCases.InvoiceSale.ISaleInvoiceService service, CancellationToken ct) =>
                Results.Ok(await service.Invoice(id, ct)))
            .RequireAuthorization(PosOdoo.WebApi.Security.PosClaims.ManagerPolicy).WithTags("Ventas")
            .WithSummary("Generar la factura de una venta cobrada (solo administrador)")
            .Produces<PosOdoo.Application.UseCases.InvoiceSale.InvoiceDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        app.MapGet("/api/sales/{id:int}/invoice", async (int id, PosOdoo.Application.UseCases.InvoiceSale.ISaleInvoiceService service, CancellationToken ct) =>
                Results.Ok(await service.GetStatus(id, ct)))
            .RequireAuthorization().WithTags("Ventas")
            .WithSummary("Estado de la factura de una venta y acciones que Odoo permite")
            .Produces<PosOdoo.Application.UseCases.InvoiceSale.InvoiceStatusDto>();

        app.MapPost("/api/sales/{id:int}/invoice/{action}", async (int id, string action, PosOdoo.Application.UseCases.InvoiceSale.ISaleInvoiceService service, CancellationToken ct) =>
                Results.Ok(await service.Change(id, action, ct)))
            .RequireAuthorization(PosOdoo.WebApi.Security.PosClaims.ManagerPolicy).WithTags("Ventas")
            .WithSummary("Cambiar el estado de la factura (post, draft, cancel) según las reglas de Odoo")
            .Produces<PosOdoo.Application.UseCases.InvoiceSale.InvoiceStatusDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        var group = app.MapGroup("/api/sales/pending").WithTags("Ventas pendientes").RequireAuthorization();

        group.MapPost("", async (SavePendingRequest request, IPendingSaleService service, CancellationToken ct) =>
            {
                var result = await service.Save(request, ct);
                return Results.Created($"/api/sales/{result.OrderId}", result);
            })
            .WithSummary("Guardar una venta sin cobrar (queda en borrador en Odoo)")
            .Produces<PendingSaleDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/{id:int}/pay", async (int id, PayPendingRequest request, IPendingSaleService service, CancellationToken ct) =>
                Results.Ok(await service.Pay(id, request, ct)))
            .WithSummary("Cobrar una venta pendiente")
            .Produces<PendingSaleDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/{id:int}/cancel", async (int id, IPendingSaleService service, CancellationToken ct) =>
            {
                await service.Cancel(id, ct);
                return Results.NoContent();
            })
            .WithSummary("Cancelar una venta pendiente (solo si sigue en borrador)")
            .ProducesProblem(StatusCodes.Status400BadRequest);
        return app;
    }
}
