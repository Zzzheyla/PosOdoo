using PosOdoo.Application.UseCases.GetSaleDetail;

namespace PosOdoo.Application.UseCases.InvoiceSale;

public record InvoiceDto(int OrderId, string OrderName, string InvoiceName);

public interface ISaleInvoiceService
{
    Task<InvoiceDto> Invoice(int orderId, CancellationToken ct = default);
}

/// <summary>
/// El administrador genera la factura de una venta ya cobrada (lo mismo que el botón "Factura" de Odoo).
/// Reglas de Odoo: solo se factura una venta Pagada o Contabilizada, una sola vez, y con un cliente identificado.
/// </summary>
internal class SaleInvoiceService(IPosErpGateway gateway, ICurrentUser currentUser) : ISaleInvoiceService
{
    public async Task<InvoiceDto> Invoice(int orderId, CancellationToken ct = default)
    {
        if (!currentUser.IsManager)
            throw new ForbiddenException("Solo el administrador puede facturar una venta.");

        var detail = await SaleAccess.Load(gateway, currentUser, orderId, ct);
        var header = detail.Header;
        switch (header.State)
        {
            case "invoiced":
                throw new ValidationException("state", $"La venta {header.Name} ya tiene factura.");
            case "draft":
                throw new ValidationException("state", $"La venta {header.Name} sigue pendiente: primero hay que cobrarla.");
            case "cancel":
                throw new ValidationException("state", $"La venta {header.Name} está cancelada y no se puede facturar.");
        }
        if (header.CustomerPartnerId <= 0)
            throw new ValidationException("customer",
                $"La venta {header.Name} es de Consumidor final: Odoo exige un cliente identificado para emitir la factura.");

        string? invoice = await gateway.InvoiceSale(orderId, ct);
        if (string.IsNullOrWhiteSpace(invoice))
            throw new SaleNotConfirmedException($"Odoo no confirmó la factura de la orden {header.Name}.", orderId);
        return new InvoiceDto(orderId, header.Name, invoice);
    }
}
