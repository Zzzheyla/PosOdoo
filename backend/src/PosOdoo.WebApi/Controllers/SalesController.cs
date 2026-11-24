using Microsoft.AspNetCore.Mvc;
using PosOdoo.Application.UseCases.GetSaleDetail;
using PosOdoo.Application.UseCases.GetSalePdf;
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

        group.MapGet("", async (int? page, int? pageSize, int? cashierId, string? state, DateTime? from,
            string? number, string? customer, string? identification, int? registerId,
            ISearchSalesInputPort inputPort, ISearchSalesOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(new SalesSearchDto(page ?? 1, pageSize ?? 20, cashierId, state, from,
                number, customer, identification, registerId), ct);
            return Results.Ok(presenter.Result);
        })
        .WithSummary("Historial de ventas con filtros (RF-13)")
        .WithDescription("Filtros segmentados, opcionales y combinables: number (N.º de orden), customer (nombre del cliente), " +
                         "identification (cédula, RUC o pasaporte), state (paid, done, invoiced, cancel), from (fecha ISO 8601) y cashierId. " +
                         "El cajero solo recibe sus propias ventas; el administrador recibe todas y puede filtrar con cashierId y registerId (caja).")
        .Produces<PagedResultDto<SaleSummaryDto>>()
        .ProducesProblem(StatusCodes.Status400BadRequest);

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

        group.MapGet("/{id:int}/pdf", async (int id,
            IGetSalePdfInputPort inputPort, IGetSalePdfOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(id, ct);
            return Results.File(presenter.Pdf!.Content, "application/pdf", presenter.Pdf.FileName);
        })
        .WithSummary("PDF imprimible de una venta")
        .WithDescription("Comprobante en A4 con los datos registrados en Odoo (cliente, cajero, líneas, totales y pagos). " +
                         "Mismos permisos que el detalle: un cajero solo descarga sus propias ventas.")
        .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
