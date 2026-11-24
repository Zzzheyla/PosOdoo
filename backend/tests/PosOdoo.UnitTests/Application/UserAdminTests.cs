using PosOdoo.Application.Admin;
using PosOdoo.Application.Exceptions;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

public class UserAdminTests
{
    readonly FakeAdminGateway gateway = new();
    UserAdminService Service(FakeCurrentUser user) => new(gateway, user);
    static CreateUserRequest Valid(string login = "luis.mora@posodoo.local", string role = "Cajero", int? caja = 2) =>
        new("Luis Mora", login, "luis12345", role, caja);

    [Fact]
    public async Task Crea_una_caja_y_la_abre_a_nombre_del_administrador()
    {
        int id = await Service(FakeCurrentUser.Manager(6)).CreateCaja(new("  Caja   5 "));
        Assert.Equal(9, id);
        Assert.Equal("caja-nueva:Caja 5:6", string.Join("|", gateway.Calls));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("Caja <1>")]
    [InlineData("Caja 1")]
    public async Task No_crea_cajas_con_nombre_invalido_o_repetido(string name)
    {
        await Assert.ThrowsAsync<ValidationException>(() => Service(FakeCurrentUser.Manager(6)).CreateCaja(new(name)));
        await Assert.ThrowsAsync<ForbiddenException>(() => Service(FakeCurrentUser.Cashier(7)).CreateCaja(new("Caja 7")));
        Assert.Empty(gateway.Calls);
    }

    [Fact]
    public async Task Edita_el_nombre_y_cambia_la_contrasena_solo_si_se_indica()
    {
        var service = Service(FakeCurrentUser.Manager(6));
        await service.UpdateUser(7, new("Carlos Mora", null));
        await service.UpdateUser(7, new("Carlos Mora", "nueva12345"));

        Assert.Equal("user:7:Carlos Mora:|user:7:Carlos Mora:nueva12345", string.Join("|", gateway.Calls));
        await Assert.ThrowsAsync<ValidationException>(() => service.UpdateUser(7, new("", null)));
        await Assert.ThrowsAsync<ValidationException>(() => service.UpdateUser(7, new("Carlos", "corta")));
        await Assert.ThrowsAsync<ForbiddenException>(() => Service(FakeCurrentUser.Cashier(7)).UpdateUser(7, new("Carlos", null)));
    }

    [Fact]
    public async Task La_contrasena_de_un_administrador_no_la_cambia_otro_administrador()
    {
        var service = Service(FakeCurrentUser.Manager(6));
        await Assert.ThrowsAsync<ValidationException>(() => service.UpdateUser(6, new("Ana Mora", "nueva12345")));
        await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateUser(99, new("Ana Mora", "nueva12345")));
        await service.UpdateUser(6, new("Ana Mora", null)); // el nombre sí se puede editar
        Assert.Equal("user:6:Ana Mora:", string.Join("|", gateway.Calls));
    }

    [Fact]
    public async Task Cierra_y_vuelve_a_abrir_una_caja_solo_cuando_corresponde()
    {
        var service = Service(FakeCurrentUser.Manager(6));
        await service.CloseCaja(1);
        await Assert.ThrowsAsync<ValidationException>(() => service.CloseCaja(1)); // ya cerrada
        await service.OpenCaja(1);
        await Assert.ThrowsAsync<ValidationException>(() => service.OpenCaja(1)); // ya abierta
        await Assert.ThrowsAsync<NotFoundException>(() => service.CloseCaja(99));
        await Assert.ThrowsAsync<ForbiddenException>(() => Service(FakeCurrentUser.Cashier(7)).CloseCaja(2));
        Assert.Equal("caja-cerrar:1|caja-abrir:1:6", string.Join("|", gateway.Calls));
    }

    [Fact]
    public async Task Solo_se_elimina_una_caja_sin_cajeros_y_nunca_la_ultima()
    {
        var service = Service(FakeCurrentUser.Manager(6));
        await Assert.ThrowsAsync<ValidationException>(() => service.DeleteCaja(1)); // tiene a Carlos
        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteCaja(99));
        await service.DeleteCaja(2);
        Assert.Equal("caja-eliminar:2", string.Join("|", gateway.Calls));

        gateway.CajasList.RemoveAt(0); // queda una sola, vacía
        await Assert.ThrowsAsync<ValidationException>(() => service.DeleteCaja(2));
        await Assert.ThrowsAsync<ForbiddenException>(() => Service(FakeCurrentUser.Cashier(7)).DeleteCaja(2));
    }

    [Fact]
    public async Task Un_cajero_no_puede_administrar()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => Service(FakeCurrentUser.Cashier(7)).ListUsers());
        await Assert.ThrowsAsync<ForbiddenException>(() => Service(FakeCurrentUser.Cashier(7)).CreateUser(Valid()));
        Assert.Empty(gateway.Calls);
    }

    [Fact]
    public async Task Crea_el_usuario_y_lo_asigna_a_su_caja()
    {
        int id = await Service(FakeCurrentUser.Manager(6)).CreateUser(Valid());

        Assert.Equal(50, id);
        Assert.Equal("create:luis.mora@posodoo.local:Cashier|caja:50:2", string.Join("|", gateway.Calls));
    }

    [Theory]
    [InlineData("", "luis.mora@posodoo.local", "luis12345", "Cajero")]
    [InlineData("Luis Mora", "no-es-correo", "luis12345", "Cajero")]
    [InlineData("Luis Mora", "luis.mora@posodoo.local", "corta", "Cajero")]
    [InlineData("Luis Mora", "luis.mora@posodoo.local", "con espacio 1", "Cajero")]
    [InlineData("Luis Mora", "luis.mora@posodoo.local", "luis12345", "Jefe")]
    public async Task Rechaza_datos_invalidos(string name, string login, string password, string role)
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            Service(FakeCurrentUser.Manager(6)).CreateUser(new(name, login, password, role, null)));
        Assert.Empty(gateway.Calls);
    }

    [Fact]
    public async Task Rechaza_un_correo_repetido_y_una_caja_inexistente()
    {
        var service = Service(FakeCurrentUser.Manager(6));
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateUser(Valid(login: "ana@posodoo.local")));
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateUser(Valid(caja: 99)));
        Assert.Empty(gateway.Calls);
    }

    [Fact]
    public async Task El_administrador_no_puede_bloquearse_ni_quitarse_el_rol()
    {
        var service = Service(FakeCurrentUser.Manager(6));
        await Assert.ThrowsAsync<ValidationException>(() => service.SetActive(6, new(false)));
        await Assert.ThrowsAsync<ValidationException>(() => service.SetRole(6, new("Cajero")));
        Assert.Empty(gateway.Calls);
    }

    [Fact]
    public async Task Cambia_rol_bloquea_y_reasigna_caja_a_otro_usuario()
    {
        var service = Service(FakeCurrentUser.Manager(6));
        await service.SetRole(7, new("Administrador"));
        await service.SetActive(7, new(false));
        await service.AssignCaja(7, new(1));
        await service.AssignCaja(7, new(null));

        Assert.Equal("role:7:Manager|active:7:False|caja:7:1|caja:7:", string.Join("|", gateway.Calls));
        await Assert.ThrowsAsync<ValidationException>(() => service.AssignCaja(7, new(99)));
    }
}
