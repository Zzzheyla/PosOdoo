namespace PosOdoo.Application.Dtos;

public record ProductDto(
    int Id,
    string Name,
    string? Code,
    string? Barcode,
    decimal UnitPrice,
    decimal TaxRatePercent,
    decimal UnitPriceWithTax,
    decimal? QuantityAvailable,
    bool TracksStock = false);

public record ProductCategoryDto(int Id, string Name);

public record ProductStockDto(int Id, bool TracksStock, decimal? QuantityAvailable);
