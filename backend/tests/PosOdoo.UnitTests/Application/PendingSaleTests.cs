using Microsoft.Extensions.Options;
using PosOdoo.Application.Dtos;
using PosOdoo.Domain.Discounts;
using PosOdoo.Application.Discounts;
using PosOdoo.Application.Exceptions;
using PosOdoo.Application.UseCases.GetActiveSession;
using PosOdoo.Application.UseCases.PendingSales;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

public class PendingSaleTests
{
    readonly FakePosErpGateway gateway = new();

    PendingSaleService Service(FakeCurrentUser? user = null)
    {
        var current = user ?? FakeCurrentUser.Cashier();
        return new PendingSaleService(gateway, new ActiveSessionFinder(gateway, current),
            new DiscountPolicyCatalog([new NoDiscountPolicy(), new MinimumAmountDiscountPolicy()],
                Options.Create(new DiscountOptions { EnabledCodes = ["TOTAL10"] })),
            new PosOdoo.Application.Validation.RegisterSaleValidator(), current);
    }

    static SavePendingRequest Request() =>
        new([new RegisterSaleLineDto(3, 1, 10m), new RegisterSaleLineDto(4, 1, 15m)]);

    [Fact]
    public async Task Guarda_la_venta_como_borrador_sin_cobrarla()
    {
        var saved = await Service().Save(Request());
        Assert.Equal("draft", saved.State);
        Assert.Equal(28.75m, saved.Total);
        Assert.Equal(0, gateway.RegisterCalls); // no pasó por el cobro normal
    }

    [Fact]
    public async Task No_guarda_una_venta_sin_productos_ni_con_la_caja_cerrada()
    {
        await Assert.ThrowsAsync<ValidationException>(() => Service().Save(new SavePendingRequest([])));
        gateway.Session = null;
        await Assert.ThrowsAsync<PosSessionUnavailableException>(() => Service().Save(Request()));
    }

    [Fact]
    public async Task Cobra_una_venta_pendiente_con_efectivo_y_calcula_el_cambio()
    {
        var saved = await Service().Save(Request());
        var paid = await Service().Pay(saved.OrderId, new PayPendingRequest(1, 30m));
        Assert.Equal("paid", paid.State);
        Assert.Equal(1.25m, paid.Change);
        Assert.Equal(28.75m, gateway.LastPendingPayment!.Total);
    }

    [Fact]
    public async Task No_cobra_con_efectivo_insuficiente_ni_con_un_metodo_no_valido()
    {
        var saved = await Service().Save(Request());
        await Assert.ThrowsAsync<ValidationException>(() => Service().Pay(saved.OrderId, new PayPendingRequest(1, 10m)));
        await Assert.ThrowsAsync<ValidationException>(() => Service().Pay(saved.OrderId, new PayPendingRequest(99)));
        await Assert.ThrowsAsync<ValidationException>(() => Service().Pay(saved.OrderId, new PayPendingRequest(3))); // cuenta de cliente
        Assert.Null(gateway.LastPendingPayment);
    }

    [Fact]
    public async Task Cancela_solo_una_venta_pendiente()
    {
        var saved = await Service().Save(Request());
        await Service().Cancel(saved.OrderId);
        Assert.Equal("cancel", gateway.Saved.Values.Single().State);
        // ya cancelada: no se puede cancelar ni cobrar
        await Assert.ThrowsAsync<ValidationException>(() => Service().Cancel(saved.OrderId));
        await Assert.ThrowsAsync<ValidationException>(() => Service().Pay(saved.OrderId, new PayPendingRequest(1, 30m)));
    }

    [Fact]
    public async Task Una_venta_ya_pagada_no_se_puede_cancelar()
    {
        var saved = await Service().Save(Request());
        await Service().Pay(saved.OrderId, new PayPendingRequest(2));
        await Assert.ThrowsAsync<ValidationException>(() => Service().Cancel(saved.OrderId));
    }

    [Fact]
    public async Task Un_cajero_no_toca_las_pendientes_de_otro_pero_el_administrador_si_las_cancela()
    {
        var saved = await Service(FakeCurrentUser.Cashier(7)).Save(Request());
        await Assert.ThrowsAsync<ForbiddenException>(() => Service(FakeCurrentUser.Cashier(8)).Cancel(saved.OrderId));
        await Service(FakeCurrentUser.Manager(6)).Cancel(saved.OrderId);
        Assert.Equal("cancel", gateway.Saved.Values.Single().State);
    }
}
