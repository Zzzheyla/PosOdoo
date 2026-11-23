namespace PosOdoo.Application.UseCases.FindCustomer;

public interface IFindCustomerInputPort
{
    Task Handle(string? identification, CancellationToken ct = default);
}

public interface IFindCustomerOutputPort
{
    CustomerDto? Customer { get; }
    Task Handle(ErpCustomer customer, CustomerIdentification identification);
}

/// <summary>Busca un cliente en Odoo por cédula, RUC o pasaporte (valida el número antes de consultar).</summary>
internal class FindCustomerInteractor(IPosErpGateway gateway, IFindCustomerOutputPort outputPort) : IFindCustomerInputPort
{
    public async Task Handle(string? identification, CancellationToken ct = default)
    {
        CustomerIdentification id;
        try
        {
            id = CustomerIdentification.Create(CustomerIdentification.DetectType(identification), identification);
        }
        catch (DomainException ex)
        {
            throw new ValidationException("identification", ex.Message);
        }

        var customer = await gateway.FindCustomer(id.Number, ct)
            ?? throw new NotFoundException($"No hay un cliente registrado con la identificación {id.Number}.");
        await outputPort.Handle(customer, id);
    }
}
