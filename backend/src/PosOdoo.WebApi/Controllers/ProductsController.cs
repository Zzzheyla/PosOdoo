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
        }).WithTags("Productos").RequireAuthorization();
        return app;
    }
}
