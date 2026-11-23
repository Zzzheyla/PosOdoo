using PosOdoo.Application.UseCases.GetProductCategories;
using PosOdoo.Application.UseCases.GetProductStock;
using PosOdoo.Application.UseCases.SearchProducts;

namespace PosOdoo.WebApi.Controllers;

public static class ProductsController
{
    public static WebApplication UseProductsController(this WebApplication app)
    {
        app.MapGet("/api/products", async (string? name, string? code, string? barcode, int? categoryId,
            ISearchProductsInputPort inputPort, ISearchProductsOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(name, code, barcode, categoryId, ct);
            return Results.Ok(presenter.Products);
        })
        .WithTags("Productos").RequireAuthorization()
        .WithSummary("Consultar el catálogo del POS (RF-01, RF-02)")
        .WithDescription("Productos de Odoo habilitados para el Punto de venta, con precio sin IVA, tasa de IVA y precio con IVA. " +
                         "name, code y barcode son filtros separados que se combinan (máx. 50 resultados): el nombre ignora tildes, " +
                         "el código y el nombre buscan coincidencias parciales desde 3 caracteres, el código de barras por prefijo. " +
                         "categoryId filtra por categoría del POS.")
        .Produces<IReadOnlyList<ProductDto>>()
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        app.MapGet("/api/products/stock", async (string? ids,
            IGetProductStockInputPort inputPort, IGetProductStockOutputPort presenter, CancellationToken ct) =>
        {
            // ids=3,4,5 (los productos a la vista). Un valor que no es número se rechaza con un 400 en español.
            var list = new List<int>();
            foreach (var part in (ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!int.TryParse(part, out int id))
                    throw new ValidationException("ids", "Los identificadores de producto deben ser números enteros separados por comas.");
                list.Add(id);
            }
            await inputPort.Handle(list, ct);
            return Results.Ok(presenter.Stock);
        })
        .WithTags("Productos").RequireAuthorization()
        .WithSummary("Stock actual de unos productos")
        .WithDescription("Inventario de Odoo (qty_available) de los productos indicados en ids (máx. 100). El POS lo consulta cada " +
                         "pocos segundos para reflejar cambios de stock hechos en Odoo sin recargar el catálogo.")
        .Produces<IReadOnlyList<ProductStockDto>>()
        .ProducesProblem(StatusCodes.Status400BadRequest);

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
