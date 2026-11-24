using PosOdoo.Application.UseCases.GetSaleDetail;

namespace PosOdoo.Application.UseCases.InvoiceSale;

public record InvoiceDto(int OrderId, string OrderName, string InvoiceName);

/// <summary>Estado de la factura de una venta y las acciones que Odoo permite en ese estado.</summary>
public record InvoiceStatusDto(bool HasInvoice, string? Name, string? State, string? PaymentState, bool SessionClosed, IReadOnlyList<string> Actions);

public interface ISaleInvoiceService
{
    Task<InvoiceDto> Invoice(int orderId, CancellationToken ct = default);
    Task<InvoiceStatusDto> GetStatus(int orderId, CancellationToken ct = default);
    Task<InvoiceStatusDto> Change(int orderId, string action, CancellationToken ct = default);
}

/// <summary>Reglas de Odoo para cambiar el estado de una factura (account.move).</summary>
public static class InvoiceRules
{
    public const string Post = "post", Draft = "draft", Cancel = "cancel";

    /// <summary>
    /// Reglas de Odoo (verificadas): borrador → publicar o cancelar; publicada sin pagar → solo volver a borrador, y únicamente si
    /// la sesión de su caja ya está cerrada (el POS lo exige); cancelada → volver a borrador; pagada → ninguna.
    /// Una publicada no se cancela directo: primero pasa a borrador.
    /// </summary>
    public static IReadOnlyList<string> AllowedActions(string state, string paymentState, bool sessionClosed = true) => state switch
    {
        "draft" => [Post, Cancel],
        "posted" when paymentState is "not_paid" or "partial" => sessionClosed ? [Draft] : [],
        "cancel" => [Draft],
        _ => [],
    };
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

    public async Task<InvoiceStatusDto> GetStatus(int orderId, CancellationToken ct = default)
    {
        await SaleAccess.Load(gateway, currentUser, orderId, ct);
        return ToDto(await gateway.GetInvoice(orderId, ct));
    }

    public async Task<InvoiceStatusDto> Change(int orderId, string action, CancellationToken ct = default)
    {
        if (!currentUser.IsManager)
            throw new ForbiddenException("Solo el administrador puede cambiar el estado de una factura.");
        var invoice = await gateway.GetInvoice(orderId, ct)
            ?? throw new ValidationException("state", "La venta no tiene factura.");
        var allowed = InvoiceRules.AllowedActions(invoice.State, invoice.PaymentState, invoice.SessionClosed);
        if (!allowed.Contains(action))
            throw new ValidationException("state", allowed.Count == 0
                ? (invoice.State == "posted" && invoice.PaymentState is "not_paid" or "partial"
                    ? $"Para restablecer la factura {invoice.Name} a borrador primero hay que cerrar la caja de esa venta (Administración → Cajas)."
                    : $"La factura {invoice.Name} ya está pagada: Odoo no permite modificarla.")
                : $"Odoo no permite esa acción sobre la factura {invoice.Name} en su estado actual.");
        var after = await gateway.ChangeInvoiceState(invoice.Id, action, ct);
        if (after.State == invoice.State)
            throw new SaleNotConfirmedException($"Odoo no cambió el estado de la factura {invoice.Name}.", orderId);
        return ToDto(after with { SessionClosed = invoice.SessionClosed });
    }

    InvoiceStatusDto ToDto(ErpInvoice? invoice) => invoice is null
        ? new(false, null, null, null, true, [])
        : new(true, invoice.Name, invoice.State, invoice.PaymentState, invoice.SessionClosed,
            currentUser.IsManager ? InvoiceRules.AllowedActions(invoice.State, invoice.PaymentState, invoice.SessionClosed) : []);
}
