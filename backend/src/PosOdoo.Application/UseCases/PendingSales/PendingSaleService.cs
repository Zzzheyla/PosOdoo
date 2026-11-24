using PosOdoo.Application.Discounts;
using PosOdoo.Application.UseCases.GetActiveSession;
using PosOdoo.Application.UseCases.GetSaleDetail;
using PosOdoo.Application.UseCases.RegisterSale;
using PosOdoo.Domain.Payments;

namespace PosOdoo.Application.UseCases.PendingSales;

/// <summary>Venta guardada sin cobrar. Pendiente = orden en borrador en Odoo: no mueve stock ni caja hasta cobrarse.</summary>
public record SavePendingRequest(
    IReadOnlyList<RegisterSaleLineDto>? Lines, string? DiscountCode = null, SaleCustomerDto? Customer = null);

public record PayPendingRequest(int PaymentMethodId, decimal? CashReceived = null);

public record PendingSaleDto(int OrderId, string OrderName, string State, decimal Total, decimal AmountReceived, decimal Change);

public interface IPendingSaleService
{
    Task<PendingSaleDto> Save(SavePendingRequest request, CancellationToken ct = default);
    Task<PendingSaleDto> Pay(int orderId, PayPendingRequest request, CancellationToken ct = default);
    Task Cancel(int orderId, CancellationToken ct = default);
}

/// <summary>
/// Flujo "guardar sin cobrar": la venta se guarda como borrador, y después se cobra o se cancela.
/// Solo una orden en borrador se puede cancelar (así lo exige Odoo). El cajero gestiona las suyas; el administrador, todas.
/// </summary>
internal class PendingSaleService(
    IPosErpGateway gateway,
    ActiveSessionFinder sessionFinder,
    DiscountPolicyCatalog discountCatalog,
    RegisterSaleValidator validator,
    ICurrentUser currentUser) : IPendingSaleService
{
    public async Task<PendingSaleDto> Save(SavePendingRequest request, CancellationToken ct = default)
    {
        // El método de pago no se conoce todavía: se usa uno de relleno solo para reutilizar las validaciones de estructura.
        var errors = validator.Validate(new RegisterSaleDto(request.Lines, 1, request.DiscountCode, null, request.Customer));
        if (errors.Count > 0) throw new ValidationException(errors);

        var session = await sessionFinder.Find("La venta no se guardó.", ct);
        string uuid = Guid.NewGuid().ToString("D");
        var sale = new SaleAggregate(uuid);
        sale.AssignCashier(currentUser.UserId);
        await AddLines(sale, request.Lines!, ct);

        var policy = discountCatalog.Find(request.DiscountCode)
            ?? throw new ValidationException("DiscountCode", $"El descuento \"{request.DiscountCode}\" no existe o no está autorizado.");
        try { sale.ApplyDiscount(policy.Code, policy.Evaluate(sale)); }
        catch (DomainException ex) { throw new ValidationException(ex.PropertyName, ex.Message); }

        var customer = await CustomerResolution.Resolve(gateway, request.Customer, ct);
        sale.AssignCustomer(customer.PartnerId, customer.Name);

        var record = await gateway.SavePendingSale(new PendingSaleRegistration(sale, session.Id, uuid), ct);
        if (record.State != "draft")
            throw new SaleNotConfirmedException($"Odoo guardó la orden {record.Name} con un estado inesperado ({record.State}).", record.Id);
        if (!Money.AreEqual(record.AmountTotal, sale.Total))
            throw new SaleNotConfirmedException(
                $"El total guardado por Odoo (${record.AmountTotal:N2}) no coincide con el calculado (${sale.Total:N2}). Revise la orden {record.Name}.", record.Id);
        return new PendingSaleDto(record.Id, record.Name, record.State, record.AmountTotal, 0m, 0m);
    }

    public async Task<PendingSaleDto> Pay(int orderId, PayPendingRequest request, CancellationToken ct = default)
    {
        if (request.PaymentMethodId <= 0)
            throw new ValidationException("PaymentMethodId", "Debe seleccionar un método de pago.");
        if (request.CashReceived is < 0)
            throw new ValidationException("CashReceived", "El efectivo recibido no puede ser negativo.");
        if (request.CashReceived > TextRules.MaxCashReceived)
            throw new ValidationException("CashReceived", "El efectivo recibido no puede superar $100 000.");

        var detail = await LoadPending(orderId, "cobrar", ct);
        var session = await sessionFinder.Find("No se puede cobrar.", ct);
        var method = session.PaymentMethods.FirstOrDefault(m => m.Id == request.PaymentMethodId);
        if (method is null || !method.IsSupported)
            throw new ValidationException("PaymentMethodId", "El método de pago no está configurado para esta caja o no está permitido.");

        // El stock puede haber cambiado desde que se guardó la venta.
        await EnsureStock(detail.Lines, ct);

        decimal total = detail.Header.AmountTotal;
        SalePayment payment;
        try
        {
            payment = method.Type == "cash" ? SalePayment.Cash(total, request.CashReceived) : SalePayment.Exact(total);
        }
        catch (DomainException ex) { throw new ValidationException("CashReceived", ex.Message); }

        var record = await gateway.PayPendingSale(new PendingSalePayment(
            orderId, detail.Header.Uuid, session.Id, method.Id, total, detail.Header.AmountTax,
            payment.AmountReceived, payment.Change), ct);
        if (!record.IsPaid)
            throw new SaleNotConfirmedException(
                $"Odoo no confirmó el cobro de la orden {record.Name} (estado: {record.State}).", record.Id);
        return new PendingSaleDto(record.Id, record.Name, record.State, record.AmountTotal, payment.AmountReceived, payment.Change);
    }

    public async Task Cancel(int orderId, CancellationToken ct = default)
    {
        var detail = await LoadPending(orderId, "cancelar", ct);
        string state = await gateway.CancelPendingSale(detail.Header.Id, ct);
        if (state != "cancel")
            throw new SaleNotConfirmedException($"Odoo no canceló la orden {detail.Header.Name} (estado: {state}).", orderId);
    }

    async Task<ErpSaleDetail> LoadPending(int orderId, string action, CancellationToken ct)
    {
        var detail = await SaleAccess.Load(gateway, currentUser, orderId, ct);
        if (detail.Header.State != "draft")
            throw new ValidationException("state",
                $"Solo se puede {action} una venta pendiente. La orden {detail.Header.Name} ya está en otro estado y Odoo no permite cambiarla.");
        return detail;
    }

    async Task AddLines(SaleAggregate sale, IReadOnlyList<RegisterSaleLineDto> lines, CancellationToken ct)
    {
        var products = (await gateway.GetProductsByIds(lines.Select(l => l.ProductId).Distinct(), ct)).ToDictionary(p => p.Id);
        List<ValidationError> errors = [];
        Dictionary<int, decimal> requested = [];
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (!products.TryGetValue(line.ProductId, out var product))
            {
                errors.Add(new($"Lines[{i}].ProductId", $"El producto {line.ProductId} no existe en Odoo."));
                continue;
            }
            if (line.UnitPrice is decimal shown && !Money.AreEqual(shown, product.UnitPrice))
            {
                errors.Add(new($"Lines[{i}].UnitPrice", $"El precio de \"{product.Name}\" cambió a ${product.UnitPrice:N2}. Actualice el carrito."));
                continue;
            }
            requested[product.Id] = requested.GetValueOrDefault(product.Id) + line.Quantity;
            if (product.SellableStock is decimal stock && requested[product.Id] > stock)
            {
                errors.Add(new($"Lines[{i}].Quantity", stock <= 0
                    ? $"\"{product.Name}\" no tiene stock disponible."
                    : $"Stock insuficiente de \"{product.Name}\": hay {stock:N0} unidad(es) y se piden {requested[product.Id]}."));
                continue;
            }
            try { sale.AddLine(product, line.Quantity); }
            catch (DomainException ex) { errors.Add(new($"Lines[{i}].{ex.PropertyName}", ex.Message)); }
        }
        if (errors.Count > 0) throw new ValidationException(errors);
    }

    async Task EnsureStock(IReadOnlyList<ErpSaleLine> lines, CancellationToken ct)
    {
        var products = (await gateway.GetProductsByIds(lines.Select(l => l.ProductId).Distinct(), ct)).ToDictionary(p => p.Id);
        List<ValidationError> errors = [];
        foreach (var group in lines.GroupBy(l => l.ProductId))
        {
            decimal qty = group.Sum(l => l.Quantity);
            if (products.TryGetValue(group.Key, out var product) && product.SellableStock is decimal stock && qty > stock)
                errors.Add(new("Lines", $"Stock insuficiente de \"{product.Name}\": hay {stock:N0} unidad(es) y la venta pendiente pide {qty:N0}."));
        }
        if (errors.Count > 0) throw new ValidationException(errors);
    }
}
