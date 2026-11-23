using PosOdoo.Application.Dtos;
using PosOdoo.Application.Exceptions;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

/// <summary>Venta a nombre del cajero, cliente ecuatoriano y cobro en efectivo con cambio.</summary>
public class CashierCustomerAndCashTests
{
    readonly RegisterSaleFixture Fx = new();

    [Fact]
    public async Task La_venta_se_registra_a_nombre_del_cajero_autenticado()
    {
        Fx.CurrentUser = FakeCurrentUser.Cashier(7);

        await Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), TestData.NewKey());

        Assert.Equal(7, Fx.Gateway.LastRegistration!.Sale.CashierUserId);
        Assert.Equal("Usuario 7", Fx.Output.Result!.CashierName);
    }

    [Fact]
    public async Task Sin_cliente_se_usa_Consumidor_Final()
    {
        await Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), TestData.NewKey());

        Assert.Equal(FakePosErpGateway.FinalConsumer.PartnerId, Fx.Gateway.LastRegistration!.Sale.CustomerPartnerId);
        Assert.Equal("Consumidor final", Fx.Output.Result!.CustomerName);
        Assert.Equal(0, Fx.Gateway.CreatedCustomers);
    }

    [Fact]
    public async Task Un_cliente_existente_se_reutiliza_por_su_cedula()
    {
        var customer = new SaleCustomerDto("cedula", "1710034065", null, null);

        await Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(customer: customer), TestData.NewKey());

        Assert.Equal(13, Fx.Gateway.LastRegistration!.Sale.CustomerPartnerId);
        Assert.Equal(0, Fx.Gateway.CreatedCustomers);
    }

    [Fact]
    public async Task Un_cliente_nuevo_se_crea_en_Odoo_con_su_RUC()
    {
        var customer = new SaleCustomerDto("ruc", "1790011674001", "Comercial Andina S.A.", "ventas@andina.ec");

        await Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(customer: customer), TestData.NewKey());

        Assert.Equal(1, Fx.Gateway.CreatedCustomers);
        Assert.Equal("Comercial Andina S.A.", Fx.Output.Result!.CustomerName);
    }

    [Fact]
    public async Task Una_cedula_invalida_se_rechaza_y_la_venta_no_se_envia()
    {
        var customer = new SaleCustomerDto("cedula", "1710034064", "Juan Pérez", null);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(customer: customer), TestData.NewKey()));

        Assert.Contains(ex.Errors, e => e.PropertyName == "Customer.Identification");
        Assert.Equal(0, Fx.Gateway.RegisterCalls);
        Assert.Equal(0, Fx.Gateway.CreatedCustomers);
    }

    [Fact]
    public async Task Un_cliente_nuevo_sin_nombre_se_rechaza()
    {
        var customer = new SaleCustomerDto("cedula", "0926687856", "", null);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(customer: customer), TestData.NewKey()));

        Assert.Contains(ex.Errors, e => e.PropertyName == "Customer.Name");
        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task En_efectivo_registra_lo_recibido_y_el_cambio()
    {
        await Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(cashReceived: 50m), TestData.NewKey());

        var payment = Fx.Gateway.LastRegistration!.Sale.Payment!;
        Assert.Equal(50m, payment.AmountReceived);
        Assert.Equal(21.25m, payment.Change);
        Assert.Equal(50m, Fx.Output.Result!.AmountReceived);
        Assert.Equal(21.25m, Fx.Output.Result.Change);
    }

    [Fact]
    public async Task Rechaza_efectivo_insuficiente_sin_enviar_la_venta()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(cashReceived: 20m), TestData.NewKey()));

        Assert.Contains(ex.Errors, e => e.PropertyName == "CashReceived");
        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task Con_tarjeta_se_ignora_el_efectivo_y_se_cobra_el_total_exacto()
    {
        var dto = RegisterSaleFixture.TwoProductsCash(cashReceived: 100m) with { PaymentMethodId = 2 };

        await Fx.CreateInteractor().Handle(dto, TestData.NewKey());

        Assert.Equal(28.75m, Fx.Gateway.LastRegistration!.Sale.Payment!.AmountReceived);
        Assert.Equal(0m, Fx.Output.Result!.Change);
    }
}
