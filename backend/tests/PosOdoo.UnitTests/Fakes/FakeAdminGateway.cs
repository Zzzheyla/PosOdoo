using PosOdoo.Application.Admin;
using PosOdoo.Application.Security;

namespace PosOdoo.UnitTests.Fakes;

public class FakeAdminGateway : IAdminGateway
{
    public HashSet<string> Logins { get; } = ["ana@posodoo.local"];
    public HashSet<int> Cajas { get; } = [1, 2];
    public List<string> Calls { get; } = [];

    public Task<IReadOnlyList<AdminUserDto>> ListUsers(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<AdminUserDto>>(
        [
            new(6, "Ana Administradora", "ana@posodoo.local", "Administrador", true, null, null),
            new(7, "Carlos Cajero", "carlos@posodoo.local", "Cajero", true, 1, "Caja 1"),
        ]);
    public Task<ProfileDto?> GetProfile(int userId, CancellationToken ct = default) =>
        Task.FromResult<ProfileDto?>(userId == 7 ? new("Carlos Cajero", "cajero1@posodoo.local") : null);
    public Task UpdateProfile(int userId, string name, string login, string? newPassword, CancellationToken ct = default)
    {
        Calls.Add($"perfil:{userId}:{name}:{login}:{newPassword}");
        return Task.CompletedTask;
    }
    public List<AdminCajaDto> CajasList { get; } = [new(1, "Caja 1", ["Carlos"]), new(2, "Caja 2", [])];
    public Task<IReadOnlyList<AdminCajaDto>> ListCajas(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<AdminCajaDto>>(CajasList);
    public Task UpdateUser(int userId, string name, string? password, CancellationToken ct = default)
    {
        Calls.Add($"user:{userId}:{name}:{password}");
        return Task.CompletedTask;
    }
    public Task CloseCaja(int cajaId, CancellationToken ct = default)
    {
        Calls.Add($"caja-cerrar:{cajaId}");
        CajasList[CajasList.FindIndex(c => c.Id == cajaId)] = CajasList.First(c => c.Id == cajaId) with { IsOpen = false };
        return Task.CompletedTask;
    }
    public Task OpenCaja(int cajaId, int openedByUserId, CancellationToken ct = default)
    {
        Calls.Add($"caja-abrir:{cajaId}:{openedByUserId}");
        CajasList[CajasList.FindIndex(c => c.Id == cajaId)] = CajasList.First(c => c.Id == cajaId) with { IsOpen = true };
        return Task.CompletedTask;
    }
    public Task DeleteCaja(int cajaId, CancellationToken ct = default) { Calls.Add($"caja-eliminar:{cajaId}"); return Task.CompletedTask; }
    public Task<bool> LoginExists(string login, CancellationToken ct = default) => Task.FromResult(Logins.Contains(login));
    public HashSet<string> CajaNames { get; } = ["caja 1", "caja 2"];
    public Task<bool> CajaNameExists(string name, CancellationToken ct = default) => Task.FromResult(CajaNames.Contains(name.ToLowerInvariant()));
    public Task<int> CreateCaja(string name, int openedByUserId, CancellationToken ct = default)
    {
        Calls.Add($"caja-nueva:{name}:{openedByUserId}");
        return Task.FromResult(9);
    }
    public Task<bool> CajaExists(int cajaId, CancellationToken ct = default) => Task.FromResult(Cajas.Contains(cajaId));
    public Task<int> CreateUser(string name, string login, string password, PosRole role, CancellationToken ct = default)
    {
        Calls.Add($"create:{login}:{role}");
        return Task.FromResult(50);
    }
    public Task SetRole(int userId, PosRole role, CancellationToken ct = default) { Calls.Add($"role:{userId}:{role}"); return Task.CompletedTask; }
    public Task SetActive(int userId, bool active, CancellationToken ct = default) { Calls.Add($"active:{userId}:{active}"); return Task.CompletedTask; }
    public Task AssignCaja(int userId, int? cajaId, CancellationToken ct = default) { Calls.Add($"caja:{userId}:{cajaId}"); return Task.CompletedTask; }
}
