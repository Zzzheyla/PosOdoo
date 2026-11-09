using PosOdoo.Domain.Products;

namespace PosOdoo.UnitTests.Fakes;

/// <summary>Datos equivalentes a los reales de la instancia Odoo (docs/evidencias/bloque-a).</summary>
public static class TestData
{
    public static CatalogProduct Cuaderno => new(3, "Cuaderno universitario", "PROD-001", null, 10m, [1], 15m, true, true, null);
    public static CatalogProduct Boligrafo => new(4, "Bolígrafo azul", "PROD-002", null, 15m, [1], 15m, true, true, null);
    public static CatalogProduct ServiceFee => new(2, "Service Fee", "FEE", null, 0m, [], 0m, true, true, null);
    public static CatalogProduct NoHabilitado => new(9, "Producto sin POS", "PROD-009", null, 5m, [1], 15m, false, true, null);

    public static string NewKey() => Guid.NewGuid().ToString();
}
