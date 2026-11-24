namespace PosOdoo.Application.UseCases.RegisterSale;

/// <summary>Cliente de una venta: Consumidor Final o el identificado (se crea en Odoo si no existe). Lo usan el cobro y las ventas pendientes.</summary>
internal static class CustomerResolution
{
    public static async Task<ErpCustomer> Resolve(IPosErpGateway gateway, SaleCustomerDto? data, CancellationToken ct)
    {
        if (data is null || string.IsNullOrWhiteSpace(data.Identification))
            return await gateway.GetFinalConsumer(ct);

        var identification = RegisterSaleValidator.ParseIdentification(data)!;
        if (identification.Number == CustomerIdentification.FinalConsumerNumber)
            return await gateway.GetFinalConsumer(ct);

        var found = await gateway.FindCustomer(identification.Number, ct);
        if (found is not null) return found;

        string name = (data.Name ?? "").Trim();
        if (name.Length < 3)
            throw new ValidationException("Customer.Name",
                "El cliente no está registrado: ingrese su nombre completo (al menos 3 caracteres).");

        return await gateway.CreateCustomer(new NewCustomer(identification, name, data.Email?.Trim()), ct);
    }
}
