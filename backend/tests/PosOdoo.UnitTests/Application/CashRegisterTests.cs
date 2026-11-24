using PosOdoo.Application.Dtos;
using PosOdoo.Application.Exceptions;
using PosOdoo.Application.Gateways;
using PosOdoo.Application.UseCases.GetActiveSession;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

/// <summary>
/// Cajas registradoras: cada cajero vende en la caja que el administrador le asignó en Odoo. Sin caja asignada,
/// o con la caja cerrada, no se puede vender; si le quitan la caja, la siguiente venta se rechaza.
/// </summary>
public class CashRegisterTests
{
    class SessionOutput : IGetActiveSessionOutputPort
    {
        public PosSessionDto? Session { get; private set; }
        public Task Handle(PosSessionInfo session)
        {
            Session = new PosSessionDto(session.Id, session.Name, session.State, session.ConfigId, session.ConfigName, []);
            return Task.CompletedTask;
        }
    }

    static GetActiveSessionInteractor Interactor(FakePosErpGateway gateway, FakeCurrentUser user, SessionOutput output) =>
        new(new ActiveSessionFinder(gateway, user), output);

    [Fact]
    public async Task El_cajero_ve_la_sesion_de_su_caja()
    {
        var gateway = new FakePosErpGateway();
        gateway.Registers[7] = new CashRegisterInfo(2, "Caja 2");
        var output = new SessionOutput();

        await Interactor(gateway, FakeCurrentUser.Cashier(7), output).Handle();

        Assert.NotNull(output.Session);
    }

    [Fact]
    public async Task Sin_caja_asignada_no_puede_trabajar()
    {
        var gateway = new FakePosErpGateway();
        gateway.Registers[7] = null;

        var error = await Assert.ThrowsAsync<PosSessionUnavailableException>(() =>
            Interactor(gateway, FakeCurrentUser.Cashier(7), new SessionOutput()).Handle());

        Assert.Contains("caja asignada", error.Message);
    }

    [Fact]
    public async Task Con_la_caja_cerrada_dice_cual_caja_es()
    {
        var gateway = new FakePosErpGateway { Session = null };
        gateway.Registers[7] = new CashRegisterInfo(2, "Caja 2");

        var error = await Assert.ThrowsAsync<PosSessionUnavailableException>(() =>
            Interactor(gateway, FakeCurrentUser.Cashier(7), new SessionOutput()).Handle());

        Assert.Contains("Caja 2", error.Message);
        Assert.Contains("no tiene una sesión abierta", error.Message);
    }

    [Fact]
    public async Task Si_le_quitan_la_caja_la_venta_se_rechaza_y_no_se_guarda_nada()
    {
        var fixture = new RegisterSaleFixture();
        fixture.Gateway.Registers[7] = null; // el administrador le quitó la caja (o se la pasó a otra persona)

        var error = await Assert.ThrowsAsync<PosSessionUnavailableException>(() =>
            fixture.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), TestData.NewKey()));

        Assert.Contains("caja asignada", error.Message);
        Assert.Empty(fixture.Gateway.Saved);
    }
}
