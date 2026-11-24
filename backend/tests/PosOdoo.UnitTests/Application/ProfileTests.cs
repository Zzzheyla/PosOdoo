using PosOdoo.Application.Admin;
using PosOdoo.Application.Exceptions;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

public class ProfileTests
{
    readonly FakeAdminGateway gateway = new();
    readonly FakeUserDirectory directory = new();
    ProfileService Service(int userId = 7) => new(gateway, directory, FakeCurrentUser.Cashier(userId));
    static UpdateProfileRequest Req(string? name = "Carlos Mora", string? login = "carlos.mora@posodoo.local",
        string? current = "carlos", string? next = null) => new(name, login, current, next);

    [Fact]
    public async Task Cambia_nombre_correo_y_contrasena_con_la_contrasena_actual()
    {
        await Service().Update(Req(next: "nueva12345"));
        Assert.Equal("perfil:7:Carlos Mora:carlos.mora@posodoo.local:nueva12345", string.Join("|", gateway.Calls));
    }

    [Fact]
    public async Task Sin_contrasena_nueva_no_la_cambia()
    {
        await Service().Update(Req());
        Assert.Equal("perfil:7:Carlos Mora:carlos.mora@posodoo.local:", string.Join("|", gateway.Calls));
    }

    [Theory]
    [InlineData("mala")]
    [InlineData("")]
    public async Task Exige_la_contrasena_actual_correcta(string current)
    {
        await Assert.ThrowsAsync<ValidationException>(() => Service().Update(Req(current: current)));
        Assert.Empty(gateway.Calls);
    }

    [Theory]
    [InlineData("Ca", "carlos@posodoo.local", null)]
    [InlineData("Carlos Mora", "no-es-correo", null)]
    [InlineData("Carlos Mora", "carlos@posodoo.local", "corta")]
    [InlineData("Carlos Mora", "carlos@posodoo.local", "con espacio1")]
    [InlineData("Carlos Mora", "carlos@posodoo.local", "carlos")]
    public async Task Rechaza_datos_invalidos(string name, string login, string? next)
    {
        await Assert.ThrowsAsync<ValidationException>(() => Service().Update(Req(name, login, "carlos", next)));
        Assert.Empty(gateway.Calls);
    }

    [Fact]
    public async Task No_permite_un_correo_que_ya_usa_otra_cuenta()
    {
        await Assert.ThrowsAsync<ValidationException>(() => Service().Update(Req(login: "ana@posodoo.local")));
        Assert.Empty(gateway.Calls);
    }

    [Fact]
    public async Task Cada_quien_solo_edita_su_propia_cuenta()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Service(userId: 99).Update(Req()));
        var profile = await Service().Get();
        Assert.Equal("cajero1@posodoo.local", profile.Login);
    }
}
