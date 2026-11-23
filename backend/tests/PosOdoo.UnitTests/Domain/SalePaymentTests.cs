using PosOdoo.Domain.Common;
using PosOdoo.Domain.Payments;
using PosOdoo.Domain.Sales;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Domain;

public class SalePaymentTests
{
    [Fact]
    public void En_efectivo_calcula_el_cambio()
    {
        var payment = SalePayment.Cash(28.75m, 50m);
        Assert.Equal(50m, payment.AmountReceived);
        Assert.Equal(21.25m, payment.Change);
    }

    [Fact]
    public void Sin_monto_recibido_se_asume_el_pago_exacto()
    {
        var payment = SalePayment.Cash(28.75m, null);
        Assert.Equal(28.75m, payment.AmountReceived);
        Assert.Equal(0m, payment.Change);
    }

    [Fact]
    public void Rechaza_efectivo_insuficiente_e_indica_cuanto_falta()
    {
        var ex = Assert.Throws<DomainException>(() => SalePayment.Cash(28.75m, 20m));
        Assert.Contains("Faltan $8", ex.Message);
    }

    [Fact]
    public void Con_tarjeta_se_cobra_el_monto_exacto()
    {
        var payment = SalePayment.Exact(28.75m);
        Assert.Equal(0m, payment.Change);
    }

    [Fact]
    public void El_pago_se_calcula_sobre_el_total_con_descuento()
    {
        var sale = new SaleAggregate(TestData.NewKey());
        sale.AddLine(TestData.Cuaderno, 5);   // 50 -> VOLUMEN5 -> 47.50 + IVA 7.13 = 54.63
        sale.ApplyDiscount("VOLUMEN5", new PosOdoo.Domain.Discounts.VolumeDiscountPolicy().Evaluate(sale));
        sale.SetPayment(PaymentKind.Cash, 60m);

        Assert.Equal(sale.Total, sale.Payment!.Total);
        Assert.Equal(60m - sale.Total, sale.Payment.Change);
    }
}
