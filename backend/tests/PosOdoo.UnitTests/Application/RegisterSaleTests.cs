using PosOdoo.Application.Dtos;
using PosOdoo.Application.Exceptions;
using PosOdoo.Application.Gateways;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

/// <summary>Pruebas mínimas P01 a P06 del caso de uso RegisterSale, con dobles del contrato externo.</summary>
public class RegisterSaleTests
{
    readonly RegisterSaleFixture Fx = new();

    [Fact]
    public async Task Registra_una_venta_de_dos_productos_en_efectivo()
    {
        await Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), TestData.NewKey());

        Assert.Equal(1, Fx.Gateway.RegisterCalls);
        Assert.NotNull(Fx.Output.Result);
        Assert.Equal(28.75m, Fx.Output.Result!.Total);
        Assert.Equal("paid", Fx.Output.Result.State);
        Assert.False(Fx.Output.Result.Replayed);
    }

    [Fact]
    public async Task P01_Rechaza_una_venta_sin_productos()
    {
        var dto = new RegisterSaleDto([], PaymentMethodId: 1);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => Fx.CreateInteractor().Handle(dto, TestData.NewKey()));

        Assert.Contains(ex.Errors, e => e.PropertyName == "Lines");
        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public async Task P02_Rechaza_cantidad_cero_o_negativa(decimal quantity)
    {
        var dto = new RegisterSaleDto([new RegisterSaleLineDto(3, quantity)], PaymentMethodId: 1);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => Fx.CreateInteractor().Handle(dto, TestData.NewKey()));

        Assert.Contains(ex.Errors, e => e.PropertyName == "Lines[0].Quantity");
        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task Stock_rechaza_vender_mas_unidades_de_las_que_hay_en_Odoo()
    {
        Fx.Gateway.Products[0] = TestData.Cuaderno with { TracksStock = true, QuantityAvailable = 5m };
        var dto = new RegisterSaleDto([new RegisterSaleLineDto(3, 6)], PaymentMethodId: 1, CashReceived: 100m);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => Fx.CreateInteractor().Handle(dto, TestData.NewKey()));

        Assert.Contains(ex.Errors, e => e.PropertyName == "Lines[0].Quantity" && e.Message.Contains("hay 5 unidad"));
        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task Stock_suma_las_lineas_repetidas_del_mismo_producto()
    {
        Fx.Gateway.Products[0] = TestData.Cuaderno with { TracksStock = true, QuantityAvailable = 5m };
        var dto = new RegisterSaleDto([new RegisterSaleLineDto(3, 3), new RegisterSaleLineDto(3, 3)], PaymentMethodId: 1, CashReceived: 100m);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => Fx.CreateInteractor().Handle(dto, TestData.NewKey()));

        Assert.Contains(ex.Errors, e => e.PropertyName == "Lines[1].Quantity");
        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task Stock_agotado_no_se_puede_vender()
    {
        Fx.Gateway.Products[0] = TestData.Cuaderno with { TracksStock = true, QuantityAvailable = 0m };
        var dto = new RegisterSaleDto([new RegisterSaleLineDto(3, 1)], PaymentMethodId: 1, CashReceived: 100m);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => Fx.CreateInteractor().Handle(dto, TestData.NewKey()));

        Assert.Contains(ex.Errors, e => e.Message.Contains("no tiene stock disponible"));
    }

    [Fact]
    public async Task Stock_permite_vender_hasta_el_ultimo_y_no_limita_productos_sin_inventario()
    {
        Fx.Gateway.Products[0] = TestData.Cuaderno with { TracksStock = true, QuantityAvailable = 5m };
        await Fx.CreateInteractor().Handle(
            new RegisterSaleDto([new RegisterSaleLineDto(3, 5), new RegisterSaleLineDto(4, 50)], PaymentMethodId: 1, CashReceived: 1000m),
            TestData.NewKey());

        Assert.Equal(1, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task P03_Rechaza_si_no_hay_sesion_POS_abierta()
    {
        Fx.Gateway.Session = null;

        await Assert.ThrowsAsync<PosSessionUnavailableException>(
            () => Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), TestData.NewKey()));

        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task P03_Rechaza_una_sesion_POS_cerrada()
    {
        Fx.Gateway.Session = Fx.Gateway.Session! with { State = "closed" };

        await Assert.ThrowsAsync<PosSessionUnavailableException>(
            () => Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), TestData.NewKey()));

        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task P04_Rechaza_un_producto_no_habilitado_y_no_envia_la_venta()
    {
        var dto = new RegisterSaleDto(
            [new RegisterSaleLineDto(3, 1), new RegisterSaleLineDto(TestData.NoHabilitado.Id, 1)], PaymentMethodId: 1);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => Fx.CreateInteractor().Handle(dto, TestData.NewKey()));

        Assert.Contains(ex.Errors, e => e.Message.Contains("no está habilitado"));
        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task RN03_Rechaza_si_el_precio_mostrado_no_coincide_con_Odoo()
    {
        var dto = new RegisterSaleDto([new RegisterSaleLineDto(3, 1, UnitPrice: 8m)], PaymentMethodId: 1);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => Fx.CreateInteractor().Handle(dto, TestData.NewKey()));

        Assert.Contains(ex.Errors, e => e.PropertyName == "Lines[0].UnitPrice");
        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task RF10_Rechaza_un_metodo_de_pago_no_permitido()
    {
        var dto = RegisterSaleFixture.TwoProductsCash() with { PaymentMethodId = 3 }; // pay_later

        await Assert.ThrowsAsync<ValidationException>(() => Fx.CreateInteractor().Handle(dto, TestData.NewKey()));
        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task RF08_Rechaza_un_descuento_no_autorizado_con_mensaje_claro()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash("REGALO100"), TestData.NewKey()));

        Assert.Contains("no existe o no está autorizado", ex.Errors[0].Message);
        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task P05_No_declara_exito_si_Odoo_no_responde_a_tiempo()
    {
        Fx.Gateway.RegisterFailure = new ErpUnavailableException("timeout", requestMayHaveBeenProcessed: true);

        await Assert.ThrowsAsync<SaleResultUncertainException>(
            () => Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), TestData.NewKey()));

        Assert.Equal(0, Fx.Output.Calls);   // el presenter nunca recibe un "éxito"
    }

    [Fact]
    public async Task P05_No_declara_exito_si_Odoo_no_marca_la_orden_como_pagada()
    {
        Fx.Gateway.StateToReturn = "draft";

        await Assert.ThrowsAsync<SaleNotConfirmedException>(
            () => Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), TestData.NewKey()));

        Assert.Equal(0, Fx.Output.Calls);
    }

    [Fact]
    public async Task P05_Si_Odoo_rechaza_la_venta_se_informa_el_error()
    {
        Fx.Gateway.RegisterFailure = new ErpRejectedException("Odoo rechazó la operación: sesión cerrada", 500);

        await Assert.ThrowsAsync<ErpRejectedException>(
            () => Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), TestData.NewKey()));

        Assert.Equal(0, Fx.Output.Calls);
        Assert.Empty(Fx.Store.Entries);    // se puede reintentar limpio
    }

    [Fact]
    public async Task P06_Una_peticion_repetida_no_crea_otra_venta()
    {
        string key = TestData.NewKey();
        var interactor = Fx.CreateInteractor();

        await interactor.Handle(RegisterSaleFixture.TwoProductsCash(), key);
        var first = Fx.Output.Result!;
        await interactor.Handle(RegisterSaleFixture.TwoProductsCash(), key);
        var second = Fx.Output.Result!;

        Assert.Equal(1, Fx.Gateway.RegisterCalls);
        Assert.Single(Fx.Gateway.Saved);
        Assert.Equal(first.OrderId, second.OrderId);
        Assert.True(second.Replayed);
    }

    [Fact]
    public async Task P06_Tras_un_timeout_el_reintento_recupera_la_venta_sin_duplicarla()
    {
        string key = TestData.NewKey();
        Fx.Gateway.RegisterFailure = new ErpUnavailableException("timeout", requestMayHaveBeenProcessed: true);
        Fx.Gateway.PersistBeforeFailure = true;   // Odoo sí la guardó, pero la respuesta se perdió

        await Assert.ThrowsAsync<SaleResultUncertainException>(
            () => Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), key));

        Fx.Gateway.RegisterFailure = null;
        await Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), key);

        Assert.Equal(1, Fx.Gateway.RegisterCalls);   // el reintento no volvió a enviar
        Assert.Single(Fx.Gateway.Saved);
        Assert.True(Fx.Output.Result!.Replayed);
    }

    [Fact]
    public async Task P06_La_misma_clave_con_otra_venta_se_rechaza()
    {
        string key = TestData.NewKey();
        await Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), key);

        var other = new RegisterSaleDto([new RegisterSaleLineDto(3, 7)], PaymentMethodId: 1);
        await Assert.ThrowsAsync<IdempotencyConflictException>(() => Fx.CreateInteractor().Handle(other, key));

        Assert.Equal(1, Fx.Gateway.RegisterCalls);
    }

    [Fact]
    public async Task Rechaza_una_clave_de_idempotencia_ausente_o_invalida()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => Fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), "no-es-un-uuid"));
        Assert.Equal(0, Fx.Gateway.RegisterCalls);
    }
}
