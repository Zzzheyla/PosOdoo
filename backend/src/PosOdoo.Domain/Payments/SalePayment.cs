using PosOdoo.Domain.Common;

namespace PosOdoo.Domain.Payments;

/// <summary>
/// Pago de una venta (objeto de valor). En efectivo, el cliente entrega un monto igual o mayor
/// al total y se le devuelve el cambio; con tarjeta se cobra el total exacto.
/// </summary>
public sealed record SalePayment
{
    public PaymentKind Kind { get; }
    public decimal Total { get; }
    public decimal AmountReceived { get; }
    public decimal Change => AmountReceived - Total;

    SalePayment(PaymentKind kind, decimal total, decimal received)
    {
        Kind = kind;
        Total = total;
        AmountReceived = received;
    }

    /// <param name="cashReceived">Efectivo entregado por el cliente. Si es null, se asume el monto exacto.</param>
    public static SalePayment Cash(decimal total, decimal? cashReceived)
    {
        decimal received = Money.Round(cashReceived ?? total);
        if (received < total)
            throw new DomainException(nameof(AmountReceived),
                $"El efectivo recibido (${received:N2}) no alcanza para el total (${total:N2}). Faltan ${total - received:N2}.");
        if (received > total + 10_000m)
            throw new DomainException(nameof(AmountReceived), "El efectivo recibido no es razonable para esta venta.");
        return new SalePayment(PaymentKind.Cash, total, received);
    }

    public static SalePayment Exact(decimal total) => new(PaymentKind.Exact, total, total);
}
