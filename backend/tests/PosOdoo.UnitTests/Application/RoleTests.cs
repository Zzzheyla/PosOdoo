using PosOdoo.Application.Dtos;
using PosOdoo.Application.Exceptions;
using PosOdoo.Application.Security;
using PosOdoo.Application.UseCases.GetCashiers;
using PosOdoo.Application.UseCases.GetSaleDetail;
using PosOdoo.Application.UseCases.Login;
using PosOdoo.Application.UseCases.SearchSales;
using PosOdoo.Application.Gateways;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

/// <summary>Seguridad: solo entran cuentas de Odoo con rol de POS, y cada rol ve lo que le corresponde.</summary>
public class RoleTests
{
    class CapturingLogin : ILoginOutputPort
    {
        public (DirectoryUser User, PosRole Role)? Result { get; private set; }
        public Task Handle(DirectoryUser user, PosRole role) { Result = (user, role); return Task.CompletedTask; }
    }

    class CapturingSales : ISearchSalesOutputPort
    {
        public PagedResultDto<SaleSummaryDto>? Result { get; private set; }
        public int Count { get; private set; }
        public Task Handle(IReadOnlyList<ErpSaleRecord> sales, int page, int pageSize, int totalCount, bool totalIsCapped = false)
        { Count = sales.Count; return Task.CompletedTask; }
    }

    class CapturingDetail : IGetSaleDetailOutputPort
    {
        public SaleDetailDto? Detail { get; private set; }
        public int Calls { get; private set; }
        public Task Handle(ErpSaleDetail detail) { Calls++; return Task.CompletedTask; }
    }

    class CapturingCashiers : IGetCashiersOutputPort
    {
        public IReadOnlyList<CashierDto> Cashiers { get; private set; } = [];
        public Task Handle(IEnumerable<DirectoryUser> users)
        { Cashiers = users.Select(u => new CashierDto(u.UserId, u.Name, u.Role.ToString()!)).ToList(); return Task.CompletedTask; }
    }

    [Theory]
    [InlineData("admin.pos@posodoo.local", "ana", PosRole.Manager)]
    [InlineData("cajero1@posodoo.local", "carlos", PosRole.Cashier)]
    public async Task Login_con_cuenta_de_Odoo_devuelve_el_rol_del_POS(string login, string password, PosRole expected)
    {
        var output = new CapturingLogin();
        await new LoginInteractor(new FakeUserDirectory(), output).Handle(new LoginDto(login, password));
        Assert.Equal(expected, output.Result!.Value.Role);
    }

    [Fact]
    public async Task Login_con_contrasena_incorrecta_se_rechaza() =>
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            new LoginInteractor(new FakeUserDirectory(), new CapturingLogin())
                .Handle(new LoginDto("cajero1@posodoo.local", "otra")));

    [Fact]
    public async Task Una_cuenta_sin_rol_de_Punto_de_venta_no_puede_entrar() =>
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            new LoginInteractor(new FakeUserDirectory(), new CapturingLogin())
                .Handle(new LoginDto("contador@posodoo.local", "conta")));

    [Fact]
    public async Task Login_sin_datos_es_un_error_de_validacion() =>
        await Assert.ThrowsAsync<ValidationException>(() =>
            new LoginInteractor(new FakeUserDirectory(), new CapturingLogin()).Handle(new LoginDto("", "")));

    async Task<FakePosErpGateway> GatewayWithSalesOf(params int[] cashiers)
    {
        var fx = new RegisterSaleFixture();
        foreach (int cashier in cashiers)
        {
            fx.CurrentUser = FakeCurrentUser.Cashier(cashier);
            await fx.CreateInteractor().Handle(RegisterSaleFixture.TwoProductsCash(), TestData.NewKey());
        }
        return fx.Gateway;
    }

    [Fact]
    public async Task El_cajero_solo_ve_sus_propias_ventas()
    {
        var gateway = await GatewayWithSalesOf(7, 7, 9);
        var output = new CapturingSales();

        // Aunque pida las ventas del cajero 9, el filtro se fuerza a su propio id.
        await new SearchSalesInteractor(gateway, FakeCurrentUser.Cashier(7), output).Handle(new SalesSearchDto(1, 20, CashierId: 9));

        Assert.Equal(7, gateway.LastCashierFilter);
        Assert.Equal(2, output.Count);
    }

    [Fact]
    public async Task El_administrador_ve_todas_las_ventas_y_puede_filtrar()
    {
        var gateway = await GatewayWithSalesOf(7, 7, 9);
        var all = new CapturingSales();
        var onlyNine = new CapturingSales();

        await new SearchSalesInteractor(gateway, FakeCurrentUser.Manager(), all).Handle(new SalesSearchDto(1, 20));
        await new SearchSalesInteractor(gateway, FakeCurrentUser.Manager(), onlyNine).Handle(new SalesSearchDto(1, 20, CashierId: 9));

        Assert.Equal(3, all.Count);
        Assert.Equal(1, onlyNine.Count);
    }

    [Fact]
    public async Task Un_cajero_no_puede_ver_el_detalle_de_una_venta_ajena()
    {
        var gateway = await GatewayWithSalesOf(9);
        var output = new CapturingDetail();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            new GetSaleDetailInteractor(gateway, FakeCurrentUser.Cashier(7), output).Handle(1));
        Assert.Equal(0, output.Calls);
    }

    [Fact]
    public async Task El_administrador_ve_el_detalle_de_cualquier_venta()
    {
        var gateway = await GatewayWithSalesOf(9);
        var output = new CapturingDetail();

        await new GetSaleDetailInteractor(gateway, FakeCurrentUser.Manager(), output).Handle(1);
        Assert.Equal(1, output.Calls);
    }

    [Fact]
    public async Task Solo_el_administrador_lista_los_cajeros()
    {
        var output = new CapturingCashiers();
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            new GetCashiersInteractor(new FakeUserDirectory(), FakeCurrentUser.Cashier(), output).Handle());

        await new GetCashiersInteractor(new FakeUserDirectory(), FakeCurrentUser.Manager(), output).Handle();
        Assert.Equal(2, output.Cashiers.Count);   // el contador sin rol de POS no aparece
    }
}
