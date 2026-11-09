using PosOdoo.Domain.Discounts;
using PosOdoo.Domain.Sales;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Domain;

public class DiscountPolicyTests
{
    [Fact]
    public void TOTAL10_se_rechaza_si_la_compra_no_llega_a_50()
    {
        var sale = new SaleAggregate(TestData.NewKey());
        sale.AddLine(TestData.Cuaderno, 1);

        var result = new MinimumAmountDiscountPolicy().Evaluate(sale);

        Assert.False(result.IsAllowed);
        Assert.Contains("compra mínima", result.RejectionReason);
    }

    [Fact]
    public void TOTAL10_aplica_10_por_ciento_a_todas_las_lineas()
    {
        var sale = new SaleAggregate(TestData.NewKey());
        sale.AddLine(TestData.Cuaderno, 2);   // 20
        sale.AddLine(TestData.Boligrafo, 2);  // 30

        sale.ApplyDiscount("TOTAL10", new MinimumAmountDiscountPolicy().Evaluate(sale));

        Assert.Equal(45.00m, sale.Subtotal);  // 50 - 10 %
        Assert.Equal(6.75m, sale.Tax);
        Assert.Equal(51.75m, sale.Total);
    }

    [Fact]
    public void VOLUMEN5_solo_descuenta_las_lineas_con_5_unidades_o_mas()
    {
        var sale = new SaleAggregate(TestData.NewKey());
        sale.AddLine(TestData.Cuaderno, 5);   // 50 -> 47.50
        sale.AddLine(TestData.Boligrafo, 1);  // 15 sin descuento

        sale.ApplyDiscount("VOLUMEN5", new VolumeDiscountPolicy().Evaluate(sale));

        Assert.Equal(5m, sale.Lines.First(l => l.ProductId == 3).DiscountPercent);
        Assert.Equal(0m, sale.Lines.First(l => l.ProductId == 4).DiscountPercent);
        Assert.Equal(62.50m, sale.Subtotal);
    }
}
