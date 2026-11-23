using PosOdoo.Application.Security;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

/// <summary>Bloqueo de usuarios desde Odoo: la sesión deja de valer aunque el token no haya vencido.</summary>
public class AccountStatusTests
{
    [Fact]
    public async Task Cuenta_activa_con_el_mismo_rol_sigue_entrando()
    {
        var checker = new AccountStatusChecker(new FakeUserDirectory());
        Assert.Equal(AccountStatus.Active, await checker.Check(7, PosRole.Cashier));
    }

    [Fact]
    public async Task Cuenta_archivada_en_Odoo_queda_bloqueada()
    {
        var directory = new FakeUserDirectory();
        directory.Blocked.Add(7);
        Assert.Equal(AccountStatus.Blocked, await new AccountStatusChecker(directory).Check(7, PosRole.Cashier));
    }

    [Fact]
    public async Task Cuenta_sin_permiso_de_Punto_de_venta_queda_bloqueada()
    {
        var checker = new AccountStatusChecker(new FakeUserDirectory());
        Assert.Equal(AccountStatus.Blocked, await checker.Check(8, PosRole.Cashier));
    }

    [Fact]
    public async Task Cambio_de_rol_en_Odoo_obliga_a_volver_a_entrar()
    {
        var checker = new AccountStatusChecker(new FakeUserDirectory());
        Assert.Equal(AccountStatus.RoleChanged, await checker.Check(6, PosRole.Cashier));
    }
}
