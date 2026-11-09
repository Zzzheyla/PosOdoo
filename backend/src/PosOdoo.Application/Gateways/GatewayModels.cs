namespace PosOdoo.Application.Gateways;

public record PaymentMethodInfo(int Id, string Name, string Type)
{
    /// <summary>Tipos que el POS de esta API puede registrar: efectivo y banco.
    /// "pay_later" (cuenta de cliente) requiere un cliente y queda fuera del alcance.</summary>
    public bool IsSupported => Type is "cash" or "bank";
}

public record PosSessionInfo(
    int Id,
    string Name,
    string State,
    int ConfigId,
    string ConfigName,
    IReadOnlyList<PaymentMethodInfo> PaymentMethods)
{
    public bool IsOpened => State == "opened";
}

public record ErpSaleRecord(
    int Id,
    string Name,
    string Reference,
    string Uuid,
    string State,
    DateTime DateUtc,
    decimal AmountTax,
    decimal AmountTotal,
    decimal AmountPaid,
    string? SessionName)
{
    /// <summary>Estados de Odoo que significan venta pagada y cerrada.</summary>
    public bool IsPaid => State is "paid" or "done" or "invoiced";
}

public record ErpSaleLine(
    int ProductId,
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal Subtotal,
    decimal Total);

public record ErpPayment(string PaymentMethod, decimal Amount);

public record ErpSaleDetail(ErpSaleRecord Header, IReadOnlyList<ErpSaleLine> Lines, IReadOnlyList<ErpPayment> Payments);

/// <summary>Datos que necesita el gateway para registrar una venta confirmada.</summary>
public record SaleRegistration(SaleAggregate Sale, int SessionId, int PaymentMethodId);
