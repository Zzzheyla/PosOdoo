using PosOdoo.Application.UseCases.SearchProducts;

namespace PosOdoo.WebApi.Controllers;

public static class ProductsController
{
    public static WebApplication UseProductsController(this WebApplication app)
    {
        app.MapGet("/api/products", async (string? search,
            ISearchProductsInputPort inputPort, ISearchProductsOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(search, ct);
            return Results.Ok(presenter.Products);
        })
        .WithTags("Productos").RequireAuthorization()
        .WithSummary("Consultar el catálogo del POS (RF-01, RF-02)")
        .WithDescription("Productos de Odoo habilitados para el Punto de venta, con precio sin IVA, tasa de IVA y precio con IVA. " +
                         "search busca por nombre, código interno o código de barras (máx. 50 resultados).")
        .Produces<IReadOnlyList<ProductDto>>()
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        return app;
    }
}
