namespace PosOdoo.Application.Admin;

public record AdminProductDto(int Id, string Name, string? Code, string? Barcode, decimal Price, decimal Stock, bool Storable, int? CategoryId = null);

public record CreateProductRequest(string? Name, string? Code, string? Barcode, decimal? Price, int? CategoryId, int? InitialStock);

public record UpdateProductRequest(string? Name, string? Code, string? Barcode, decimal? Price, int? CategoryId);

public record SetStockRequest(int? Quantity);
