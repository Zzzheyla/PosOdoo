using PosOdoo.Application.UseCases.FindCustomer;

namespace PosOdoo.WebApi.Controllers;

public static class CustomersController
{
    public static WebApplication UseCustomersController(this WebApplication app)
    {
        app.MapGet("/api/customers/{identification}", async (string identification,
            IFindCustomerInputPort inputPort, IFindCustomerOutputPort presenter, CancellationToken ct) =>
        {
            await inputPort.Handle(identification, ct);
            return Results.Ok(presenter.Customer);
        })
        .WithTags("Clientes").RequireAuthorization()
        .WithSummary("Buscar un cliente por cédula, RUC o pasaporte")
        .WithDescription("Valida el número (dígito verificador de cédula y RUC de Ecuador) y busca el cliente en Odoo. " +
                         "Si no existe responde 404; el cliente se crea al registrar la venta.")
        .Produces<CustomerDto>()
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }
}
