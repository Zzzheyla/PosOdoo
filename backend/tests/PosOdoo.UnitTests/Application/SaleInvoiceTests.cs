using Microsoft.Extensions.Options;
using PosOdoo.Application.Dtos;
using PosOdoo.Domain.Discounts;
using PosOdoo.Application.Discounts;
using PosOdoo.Application.Exceptions;
using PosOdoo.Application.UseCases.GetActiveSession;
using PosOdoo.Application.UseCases.InvoiceSale;
using PosOdoo.Application.UseCases.PendingSales;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

public class SaleInvoiceTests
{
    readonly FakePosErpGateway gateway = new();

    PendingSaleService Pending()
    {
        var current = FakeCurrentUser.Cashier();
        return new PendingSaleService(gateway, new ActiveSessionFinder(gateway, current),
            new DiscountPolicyCatalog([new NoDiscountPolicy(), new MinimumAmountDiscountPolicy()],
                Options.Create(new DiscountOptions { EnabledCodes = ["TOTAL10"] })),
            new PosOdoo.Application.Validation.RegisterSaleValidator(), current);
    }

    async Task<int> PaidOrder(bool withCustomer)
    {
        var saved = await Pending().Save(new SavePendingRequest([new RegisterSaleLineDto(3, 1, 10m)]));
        await Pending().Pay(saved.OrderId, new PayPendingRequest(1, 50m));
        var current = gateway.Saved.Values.First(s => s.Id == saved.OrderId);
        gateway.Saved[current.Uuid] = withCustomer
            ? current with { CustomerPartnerId = 5, CustomerName = "Cliente Uno" }
            : current with { CustomerPartnerId = 0, CustomerName = "Consumidor final" };
        return saved.OrderId;
    }

    [Fact]
    public async Task El_administrador_factura_una_venta_cobrada_con_cliente_y_solo_una_vez()
    {
        int id = await PaidOrder(true);
        var service = new SaleInvoiceService(gateway, FakeCurrentUser.Manager(6));
        var result = await service.Invoice(id);
        Assert.Equal("POSS/2026/00001", result.InvoiceName);
        await Assert.ThrowsAsync<ValidationException>(() => service.Invoice(id)); // ya facturada
    }

    [Fact]
    public async Task Una_factura_pagada_no_se_modifica_pero_una_sin_pagar_si_sigue_las_reglas()
    {
        int id = await PaidOrder(true);
        var service = new SaleInvoiceService(gateway, FakeCurrentUser.Manager(6));
        await service.Invoice(id);
        var status = await service.GetStatus(id);
        Assert.True(status.HasInvoice);
        Assert.Empty(status.Actions); // pagada: Odoo no deja tocarla
        await Assert.ThrowsAsync<ValidationException>(() => service.Change(id, "cancel"));
        Assert.Empty((await new SaleInvoiceService(gateway, FakeCurrentUser.Cashier()).GetStatus(id)).Actions);

        gateway.Invoices[id] = gateway.Invoices[id] with { PaymentState = "not_paid" }; // como una factura de Odoo sin pagar
        Assert.Equal("draft", string.Join(",", (await service.GetStatus(id)).Actions));
        Assert.Equal("draft", (await service.Change(id, "draft")).State);
        await Assert.ThrowsAsync<ValidationException>(() => service.Change(id, "draft")); // ya está en borrador
        Assert.Equal("posted", (await service.Change(id, "post")).State);
        gateway.Invoices[id] = gateway.Invoices[id] with { SessionClosed = false }; // la caja sigue abierta
        await Assert.ThrowsAsync<ValidationException>(() => service.Change(id, "draft"));
        await Assert.ThrowsAsync<ForbiddenException>(() => new SaleInvoiceService(gateway, FakeCurrentUser.Cashier()).Change(id, "cancel"));
    }

    [Fact]
    public async Task No_factura_consumidor_final_pendientes_ni_canceladas_y_el_cajero_no_puede()
    {
        var service = new SaleInvoiceService(gateway, FakeCurrentUser.Manager(6));
        await Assert.ThrowsAsync<ValidationException>(async () => await service.Invoice(await PaidOrder(false)));

        var pending = await Pending().Save(new SavePendingRequest([new RegisterSaleLineDto(3, 1, 10m)]));
        await Assert.ThrowsAsync<ValidationException>(() => service.Invoice(pending.OrderId));
        await Pending().Cancel(pending.OrderId);
        await Assert.ThrowsAsync<ValidationException>(() => service.Invoice(pending.OrderId));

        int paid = await PaidOrder(true);
        await Assert.ThrowsAsync<ForbiddenException>(() => new SaleInvoiceService(gateway, FakeCurrentUser.Cashier()).Invoice(paid));
        Assert.Empty(gateway.Invoiced);
    }
}

public class InvoiceStateRulesTests
{
    [Theory]
    [InlineData("draft", "not_paid", "post,cancel")]
    [InlineData("posted", "not_paid", "draft")]
    [InlineData("posted", "partial", "draft")]
    [InlineData("posted", "paid", "")]
    [InlineData("posted", "in_payment", "")]
    [InlineData("cancel", "not_paid", "draft")]
    public void Las_acciones_permitidas_son_las_mismas_que_en_Odoo(string state, string payment, string expected) =>
        Assert.Equal(expected, string.Join(",", InvoiceRules.AllowedActions(state, payment)));

    [Fact]
    public void Una_factura_del_POS_no_vuelve_a_borrador_con_la_sesion_abierta() =>
        Assert.Empty(InvoiceRules.AllowedActions("posted", "not_paid", sessionClosed: false));
}
