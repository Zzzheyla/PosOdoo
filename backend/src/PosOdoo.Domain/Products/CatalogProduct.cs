namespace PosOdoo.Domain.Products;

/// <summary>
/// Producto tal como lo informa el ERP. Es la única fuente de precios e impuestos (RN-03).
/// </summary>
public record CatalogProduct(
    int Id,
    string Name,
    string? Code,
    string? Barcode,
    decimal UnitPrice,
    IReadOnlyList<int> TaxIds,
    decimal TaxRatePercent,
    bool AvailableInPos,
    bool SaleOk,
    decimal? QuantityAvailable,
    bool TracksStock = false)
{
    /// <summary>Unidades que se pueden vender ahora. null = el producto no controla inventario (sin límite).</summary>
    public decimal? SellableStock => TracksStock ? Math.Max(0m, QuantityAvailable ?? 0m) : null;

    /// <summary>
    /// Un producto se puede vender en el POS si está habilitado para el POS,
    /// es vendible y tiene un precio mayor que cero (descarta productos técnicos como "Service Fee").
    /// </summary>
    public bool IsSellableInPos => AvailableInPos && SaleOk && UnitPrice > 0;
}
