namespace PosOdoo.Application.Dtos;

/// <summary>Resultado real de la operación, confirmado por Odoo (RF-12).</summary>
public record RegisterSaleResultDto(
    string IdempotencyKey,
    int OrderId,
    string OrderName,
    string Reference,
    string State,
    decimal Subtotal,
    decimal Tax,
    decimal Total,
    decimal AmountPaid,
    string DiscountCode,
    bool Replayed);
