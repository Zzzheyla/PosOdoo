namespace PosOdoo.WebApi.Controllers;

public static class EndpointsContainer
{
    public static WebApplication MapPosEndpoints(this WebApplication app)
    {
        app.UseAuthController();
        app.UseProductsController();
        app.UsePosSessionController();
        app.UseDiscountsController();
        app.UseSalesController();
        app.UseCustomersController();
        app.UseCashiersController();
        app.UseAdminController();
        app.UseProfileController();
        app.UsePendingSalesController();
        return app;
    }
}
