namespace PosOdoo.Application.Dtos;

public record SaleSummaryDto(
    int Id,
    string Name,
    string Reference,
    DateTime DateUtc,
    string State,
    decimal Tax,
    decimal Total,
    decimal AmountPaid,
    decimal Change,
    string? SessionName,
    string CashierName,
    string CustomerName);

public record PagedResultDto<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public record SaleDetailLineDto(
    int ProductId,
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal Subtotal,
    decimal Total);

/// <param name="IsChange">true si es la línea de cambio (vuelto) entregado al cliente.</param>
public record SalePaymentDto(string PaymentMethod, decimal Amount, bool IsChange);

public record SaleDetailDto(
    SaleSummaryDto Header,
    string? CustomerIdentification,
    IReadOnlyList<SaleDetailLineDto> Lines,
    IReadOnlyList<SalePaymentDto> Payments);
