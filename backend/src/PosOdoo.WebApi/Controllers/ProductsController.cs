using PosOdoo.Application.UseCases.GetProductCategories;
using PosOdoo.Application.UseCases.SearchProducts;

namespace PosOdoo.WebApi.Controllers;

public static class ProductsController
{
    public static WebApplication UseProductsController(this WebApplication app)
    {
        app.MapGet("/api/products", async (string? search, int? categoryId,
            ISearchProductsInputPort inputPort, ISearchProductsOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(search, categoryId, ct);
            return Results.Ok(presenter.Products);
        })
        .WithTags("Productos").RequireAuthorization()
        .WithSummary("Consultar el catálogo del POS (RF-01, RF-02)")
        .WithDescription("Productos de Odoo habilitados para el Punto de venta, con precio sin IVA, tasa de IVA y precio con IVA. " +
                         "search busca por nombre, código interno o código de barras (máx. 50 resultados); " +
                         "con 1 o 2 caracteres solo busca el código exacto. categoryId filtra por categoría del POS.")
        .Produces<IReadOnlyList<ProductDto>>()
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        app.MapGet("/api/products/categories", async (
            IGetProductCategoriesInputPort inputPort, IGetProductCategoriesOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(ct);
            return Results.Ok(presenter.Categories);
        })
        .WithTags("Productos").RequireAuthorization()
        .WithSummary("Categorías del Punto de venta")
        .WithDescription("Categorías (pos.category) definidas en Odoo. El frontend las usa como filtro segmentado del catálogo.")
        .Produces<IReadOnlyList<ProductCategoryDto>>();
        return app;
    }
}
