namespace PosOdoo.Application.Dtos;

/// <summary>Línea enviada por el frontend. UnitPrice es el precio que vio el operador (opcional).</summary>
public record RegisterSaleLineDto(int ProductId, decimal Quantity, decimal? UnitPrice = null);

/// <summary>Solicitud de registro de venta con pago (RF-09, RF-10, RF-11).</summary>
/// <param name="CashReceived">Efectivo entregado por el cliente (solo pagos en efectivo; null = monto exacto).</param>
/// <param name="Customer">Comprador; null = Consumidor Final.</param>
public record RegisterSaleDto(
    IReadOnlyList<RegisterSaleLineDto>? Lines,
    int PaymentMethodId,
    string? DiscountCode = null,
    decimal? CashReceived = null,
    SaleCustomerDto? Customer = null);
