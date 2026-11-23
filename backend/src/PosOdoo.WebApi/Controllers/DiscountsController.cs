using PosOdoo.Application.UseCases.GetDiscountPolicies;

namespace PosOdoo.WebApi.Controllers;

public static class DiscountsController
{
    public static WebApplication UseDiscountsController(this WebApplication app)
    {
        app.MapGet("/api/discounts", async (
            IGetDiscountPoliciesInputPort inputPort, IGetDiscountPoliciesOutputPort presenter) =>
        {
            await inputPort.Handle();
            return Results.Ok(presenter.Policies);
        })
        .WithTags("Descuentos").RequireAuthorization()
        .WithSummary("Listar las políticas de descuento habilitadas (RF-06)")
        .Produces<IReadOnlyList<DiscountPolicyDto>>();
        return app;
    }
}
