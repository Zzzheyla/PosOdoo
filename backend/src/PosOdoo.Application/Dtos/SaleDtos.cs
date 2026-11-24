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
    string CustomerName,
    string? RegisterName = null);

/// <param name="TotalIsCapped">true si hay más resultados que TotalCount (el conteo se detuvo en el máximo).</param>
public record PagedResultDto<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, bool TotalIsCapped = false);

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

/// <summary>Parámetros del historial de ventas (RF-13): filtros segmentados, todos opcionales.</summary>
/// <param name="State">paid, done, invoiced o cancel.</param>
/// <param name="From">Solo ventas desde esta fecha y hora (UTC).</param>
/// <param name="Number">Parte del número de orden.</param>
/// <param name="Customer">Parte del nombre del cliente.</param>
/// <param name="Identification">Parte de la cédula, RUC o pasaporte del cliente.</param>
public record SalesSearchDto(
    int Page = 1,
    int PageSize = 20,
    int? CashierId = null,
    string? State = null,
    DateTime? From = null,
    string? Number = null,
    string? Customer = null,
    string? Identification = null,
    int? RegisterId = null);

/// <summary>Archivo PDF de una venta.</summary>
public record SalePdfDto(string FileName, byte[] Content);
