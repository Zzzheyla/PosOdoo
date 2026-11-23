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
    decimal AmountReturn,
    string? SessionName,
    int CashierUserId,
    string CashierName,
    int CustomerPartnerId,
    string CustomerName)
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

public record ErpPayment(string PaymentMethod, decimal Amount, bool IsChange);

public record ErpSaleDetail(
    ErpSaleRecord Header,
    string? CustomerIdentification,
    IReadOnlyList<ErpSaleLine> Lines,
    IReadOnlyList<ErpPayment> Payments);

/// <summary>Cliente (res.partner) en el ERP.</summary>
public record ErpCustomer(int PartnerId, string Name, string? Identification, string? Email);

/// <summary>Datos para crear un cliente nuevo en el ERP.</summary>
public record NewCustomer(CustomerIdentification Identification, string Name, string? Email);

/// <summary>Datos que necesita el gateway para registrar una venta confirmada
/// (el agregado ya lleva cajero, cliente y pago).</summary>
public record SaleRegistration(SaleAggregate Sale, int SessionId, int PaymentMethodId);
