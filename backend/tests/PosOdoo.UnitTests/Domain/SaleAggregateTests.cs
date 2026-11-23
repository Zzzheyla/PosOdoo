using PosOdoo.Domain.Common;
using PosOdoo.Domain.Discounts;
using PosOdoo.Domain.Sales;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Domain;

public class SaleAggregateTests
{
    [Fact]
    public void Calcula_subtotal_iva_y_total_como_Odoo()
    {
        var sale = new SaleAggregate(TestData.NewKey());
        sale.AddLine(TestData.Cuaderno, 1);
        sale.AddLine(TestData.Boligrafo, 1);

        Assert.Equal(25.00m, sale.Subtotal);
        Assert.Equal(3.75m, sale.Tax);
        Assert.Equal(28.75m, sale.Total);   // mismo total verificado en Odoo (bloque-b)
    }

    [Fact]
    public void Agregar_el_mismo_producto_suma_la_cantidad()
    {
        var sale = new SaleAggregate(TestData.NewKey());
        sale.AddLine(TestData.Cuaderno, 2);
        sale.AddLine(TestData.Cuaderno, 3);

        var line = Assert.Single(sale.Lines);
        Assert.Equal(5, line.Quantity);
    }

    [Fact]
    public void No_confirma_una_venta_sin_pago()
    {
        var sale = new SaleAggregate(TestData.NewKey());
        sale.AddLine(TestData.Cuaderno, 1);
        Assert.Throws<DomainException>(sale.Confirm);
    }

    [Fact] // P01 (dominio)
    public void P01_No_confirma_una_venta_sin_productos()
    {
        var sale = new SaleAggregate(TestData.NewKey());
        var ex = Assert.Throws<DomainException>(sale.Confirm);
        Assert.Contains("al menos un producto", ex.Message);
    }

    [Theory] // P02 (dominio)
    [InlineData(0)]
    [InlineData(-1)]
    public void P02_Rechaza_cantidad_cero_o_negativa(decimal quantity)
    {
        var sale = new SaleAggregate(TestData.NewKey());
        Assert.Throws<DomainException>(() => sale.AddLine(TestData.Cuaderno, quantity));
    }

    [Fact]
    public void Rechaza_producto_no_habilitado_para_el_POS()
    {
        var sale = new SaleAggregate(TestData.NewKey());
        Assert.Throws<DomainException>(() => sale.AddLine(TestData.NoHabilitado, 1));
        Assert.Throws<DomainException>(() => sale.AddLine(TestData.ServiceFee, 1));
    }

    [Fact] // RN-06
    public void Una_venta_confirmada_no_se_edita()
    {
        var sale = new SaleAggregate(TestData.NewKey());
        sale.AddLine(TestData.Cuaderno, 1);
        sale.SetPayment(PosOdoo.Domain.Payments.PaymentKind.Cash, null);
        sale.Confirm();

        Assert.Throws<DomainException>(() => sale.AddLine(TestData.Boligrafo, 1));
        Assert.Throws<DomainException>(() => sale.ApplyDiscount("NINGUNO", DiscountEvaluation.None()));
    }
}
