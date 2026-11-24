namespace PosOdoo.Application.Admin;

public record AdminProductDto(int Id, string Name, string? Code, string? Barcode, decimal Price, decimal Stock, bool Storable);

public record CreateProductRequest(string? Name, string? Code, string? Barcode, decimal? Price, int? CategoryId, int? InitialStock);

public record SetStockRequest(int? Quantity);
