using PosOdoo.Domain.Common;
using PosOdoo.Domain.Discounts;
using PosOdoo.Domain.Payments;
using PosOdoo.Domain.Products;

namespace PosOdoo.Domain.Sales;

/// <summary>
/// Agregado raíz de la venta. Protege las reglas RN-01, RN-02, RN-04 y RN-06
/// y calcula subtotales, impuesto y total.
/// </summary>
public class SaleAggregate
{
    readonly List<SaleLine> LinesField = [];

    public SaleAggregate(string idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new DomainException(nameof(IdempotencyKey), "La venta requiere una clave de idempotencia.");
        IdempotencyKey = idempotencyKey;
    }

    /// <summary>Clave única de la operación; se usa también como uuid de la orden en Odoo.</summary>
    public string IdempotencyKey { get; }
    public SaleState State { get; private set; } = SaleState.Draft;
    public string DiscountCode { get; private set; } = "";
    public int? ErpOrderId { get; private set; }

    /// <summary>Usuario de Odoo (cajero) que realiza la venta.</summary>
    public int? CashierUserId { get; private set; }

    /// <summary>Cliente en Odoo (res.partner): Consumidor Final o el cliente identificado.</summary>
    public int? CustomerPartnerId { get; private set; }
    public string CustomerName { get; private set; } = "";

    public SalePayment? Payment { get; private set; }
    public string? ErpOrderName { get; private set; }

    public IReadOnlyCollection<SaleLine> Lines => LinesField;

    public decimal GrossAmount => LinesField.Sum(l => l.GrossAmount);
    public decimal DiscountAmount => LinesField.Sum(l => l.DiscountAmount);
    public decimal Subtotal => LinesField.Sum(l => l.Subtotal);
    public decimal Tax => LinesField.Sum(l => l.Tax);
    public decimal Total => Subtotal + Tax;

    /// <summary>Agrega un producto; si ya está en la venta, suma la cantidad.</summary>
    public void AddLine(CatalogProduct product, decimal quantity)
    {
        EnsureState(SaleState.Draft, "Una venta confirmada no se puede modificar.");

        if (quantity <= 0)
            throw new DomainException(nameof(SaleLine.Quantity),
                $"La cantidad de \"{product.Name}\" debe ser mayor que cero.");

        if (!product.IsSellableInPos)
            throw new DomainException(nameof(SaleLine.ProductId),
                $"El producto \"{product.Name}\" no está habilitado para la venta en el POS.");

        var existing = LinesField.FirstOrDefault(l => l.ProductId == product.Id);
        if (existing is null)
            LinesField.Add(new SaleLine(product, quantity));
        else
            existing.IncreaseQuantity(quantity);
    }

    /// <summary>Aplica el resultado de una política de descuento autorizada (RN-04).</summary>
    public void ApplyDiscount(string policyCode, DiscountEvaluation evaluation)
    {
        EnsureState(SaleState.Draft, "Una venta confirmada no se puede modificar.");

        if (!evaluation.IsAllowed)
            throw new DomainException(nameof(DiscountCode),
                evaluation.RejectionReason ?? "El descuento no está autorizado para esta venta.");

        foreach (var line in LinesField)
        {
            evaluation.LinePercents.TryGetValue(line.ProductId, out decimal percent);
            line.SetDiscount(percent);
        }
        DiscountCode = policyCode;
    }

    /// <summary>Registra qué cajero realiza la venta.</summary>
    public void AssignCashier(int userId)
    {
        EnsureState(SaleState.Draft, "Una venta confirmada no se puede modificar.");
        if (userId <= 0)
            throw new DomainException(nameof(CashierUserId), "La venta requiere un cajero identificado.");
        CashierUserId = userId;
    }

    /// <summary>Asocia el comprador (Consumidor Final o cliente identificado).</summary>
    public void AssignCustomer(int partnerId, string name)
    {
        EnsureState(SaleState.Draft, "Una venta confirmada no se puede modificar.");
        if (partnerId <= 0)
            throw new DomainException(nameof(CustomerPartnerId), "La venta requiere un cliente.");
        CustomerPartnerId = partnerId;
        CustomerName = name;
    }

    /// <summary>Define el pago sobre el total final (después del descuento).</summary>
    public void SetPayment(PaymentKind kind, decimal? cashReceived)
    {
        EnsureState(SaleState.Draft, "Una venta confirmada no se puede modificar.");
        Payment = kind == PaymentKind.Cash ? SalePayment.Cash(Total, cashReceived) : SalePayment.Exact(Total);
    }

    /// <summary>Confirma la venta. Desde aquí ya no se edita (RN-01, RN-06).</summary>
    public void Confirm()
    {
        EnsureState(SaleState.Draft, "La venta ya fue confirmada.");
        if (LinesField.Count == 0)
            throw new DomainException(nameof(Lines), "La venta debe contener al menos un producto.");
        if (Payment is null || Payment.Total != Total)
            throw new DomainException(nameof(Payment), "La venta debe tener un pago calculado sobre su total final.");
        State = SaleState.Confirmed;
    }

    /// <summary>Odoo confirmó el registro y el pago.</summary>
    public void MarkRegistered(int erpOrderId, string erpOrderName)
    {
        if (State is not (SaleState.Confirmed or SaleState.Uncertain))
            throw new DomainException(nameof(State), "Solo una venta confirmada puede registrarse.");
        ErpOrderId = erpOrderId;
        ErpOrderName = erpOrderName;
        State = SaleState.Registered;
    }

    /// <summary>Se envió al ERP pero no hubo confirmación.</summary>
    public void MarkUncertain()
    {
        EnsureState(SaleState.Confirmed, "Solo una venta confirmada puede quedar en estado incierto.");
        State = SaleState.Uncertain;
    }

    void EnsureState(SaleState expected, string message)
    {
        if (State != expected)
            throw new DomainException(nameof(State), message);
    }
}
