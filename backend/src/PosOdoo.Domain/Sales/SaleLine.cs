using PosOdoo.Domain.Common;
using PosOdoo.Domain.Products;

namespace PosOdoo.Domain.Sales;

/// <summary>
/// Línea de venta. Los importes se calculan por línea y se redondean por línea,
/// que es el método de redondeo por defecto de Odoo ("round per line").
/// </summary>
public class SaleLine
{
    internal SaleLine(CatalogProduct product, decimal quantity)
    {
        Product = product;
        Quantity = quantity;
    }

    public CatalogProduct Product { get; }
    public int ProductId => Product.Id;
    public string ProductName => Product.Name;
    public decimal UnitPrice => Product.UnitPrice;
    public decimal TaxRatePercent => Product.TaxRatePercent;
    public IReadOnlyList<int> TaxIds => Product.TaxIds;

    public decimal Quantity { get; private set; }
    public decimal DiscountPercent { get; private set; }

    /// <summary>Importe bruto sin descuento ni impuesto.</summary>
    public decimal GrossAmount => Money.Round(UnitPrice * Quantity);

    /// <summary>Subtotal con descuento y sin impuesto (price_subtotal en Odoo).</summary>
    public decimal Subtotal => Money.Round(UnitPrice * Quantity * (1 - DiscountPercent / 100m));

    public decimal DiscountAmount => GrossAmount - Subtotal;

    public decimal Tax => Money.Round(Subtotal * TaxRatePercent / 100m);

    /// <summary>Total con impuesto (price_subtotal_incl en Odoo).</summary>
    public decimal Total => Subtotal + Tax;

    internal void IncreaseQuantity(decimal quantity) => Quantity += quantity;

    internal void SetDiscount(decimal percent)
    {
        if (percent < 0 || percent > 100)
            throw new DomainException(nameof(DiscountPercent),
                "El porcentaje de descuento debe estar entre 0 y 100.");
        DiscountPercent = percent;
    }
}
