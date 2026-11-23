using Microsoft.AspNetCore.Mvc;
using PosOdoo.Application.UseCases.GetSaleDetail;
using PosOdoo.Application.UseCases.RegisterSale;
using PosOdoo.Application.UseCases.SearchSales;

namespace PosOdoo.WebApi.Controllers;

public static class SalesController
{
    public static WebApplication UseSalesController(this WebApplication app)
    {
        var group = app.MapGroup("/api/sales").WithTags("Ventas").RequireAuthorization();

        group.MapPost("", async (RegisterSaleDto dto,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IRegisterSaleInputPort inputPort, IRegisterSaleOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(dto, idempotencyKey, ct);
            var result = presenter.Result!;
            return result.Replayed
                ? Results.Ok(result)
                : Results.Created($"/api/sales/{result.OrderId}", result);
        })
        .WithSummary("Registrar una venta y su pago en Odoo (RF-09 a RF-12, RF-16)")
        .WithDescription("Valida productos, precios, descuento, pago y cliente contra Odoo y registra la orden con " +
                         "pos.order/sync_from_ui a nombre del cajero autenticado. En efectivo, cashReceived debe cubrir el total " +
                         "y Odoo registra el cambio. Sin customer se usa Consumidor Final. " +
                         "El encabezado Idempotency-Key (UUID) es obligatorio: repetirlo devuelve la misma venta (200) sin duplicarla.")
        .Produces<RegisterSaleResultDto>(StatusCodes.Status201Created)
        .Produces<RegisterSaleResultDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status502BadGateway)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet("", async (int? page, int? pageSize, int? cashierId,
            ISearchSalesInputPort inputPort, ISearchSalesOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(page ?? 1, pageSize ?? 20, cashierId, ct);
            return Results.Ok(presenter.Result);
        })
        .WithSummary("Historial de ventas (RF-13)")
        .WithDescription("El cajero solo recibe sus propias ventas. El administrador recibe todas y puede filtrar con cashierId.")
        .Produces<PagedResultDto<SaleSummaryDto>>();

        group.MapGet("/{id:int}", async (int id,
            IGetSaleDetailInputPort inputPort, IGetSaleDetailOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(id, ct);
            return Results.Ok(presenter.Detail);
        })
        .WithSummary("Detalle de una venta (RF-14)")
        .WithDescription("Líneas, pagos (incluido el cambio), cajero y cliente. Un cajero solo puede ver sus propias ventas (403).")
        .Produces<SaleDetailDto>()
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
