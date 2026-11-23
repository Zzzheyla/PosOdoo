namespace PosOdoo.Application.Documents;

/// <summary>Puerto: genera el PDF imprimible de una venta registrada en Odoo (comprobante de venta).</summary>
public interface ISalePdfGenerator
{
    byte[] Generate(ErpSaleDetail sale);
}
