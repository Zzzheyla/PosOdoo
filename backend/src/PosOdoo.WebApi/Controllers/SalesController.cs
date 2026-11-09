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

        // RF-09 a RF-12, RF-16: registrar venta y pago. El cliente envía Idempotency-Key (UUID).
        group.MapPost("", async (RegisterSaleDto dto,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IRegisterSaleInputPort inputPort, IRegisterSaleOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(dto, idempotencyKey, ct);
            var result = presenter.Result!;
            return result.Replayed
                ? Results.Ok(result)
                : Results.Created($"/api/sales/{result.OrderId}", result);
        });

        group.MapGet("", async (int? page, int? pageSize,
            ISearchSalesInputPort inputPort, ISearchSalesOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(page ?? 1, pageSize ?? 20, ct);
            return Results.Ok(presenter.Result);
        });

        group.MapGet("/{id:int}", async (int id,
            IGetSaleDetailInputPort inputPort, IGetSaleDetailOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(id, ct);
            return Results.Ok(presenter.Detail);
        });

        return app;
    }
}
