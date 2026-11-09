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
    string? SessionName);

public record PagedResultDto<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public record SaleDetailLineDto(
    int ProductId,
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal Subtotal,
    decimal Total);

public record SalePaymentDto(string PaymentMethod, decimal Amount);

public record SaleDetailDto(
    SaleSummaryDto Header,
    IReadOnlyList<SaleDetailLineDto> Lines,
    IReadOnlyList<SalePaymentDto> Payments);
