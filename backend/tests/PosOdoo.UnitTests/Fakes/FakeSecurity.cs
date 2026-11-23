using PosOdoo.Application.Security;

namespace PosOdoo.UnitTests.Fakes;

public class FakeCurrentUser(int userId, PosRole role, string name = "Usuario de prueba") : ICurrentUser
{
    public int UserId => userId;
    public string Name => name;
    public PosRole Role => role;

    public static FakeCurrentUser Cashier(int id = 7) => new(id, PosRole.Cashier, "Carlos Cajero");
    public static FakeCurrentUser Manager(int id = 6) => new(id, PosRole.Manager, "Ana Administradora");
}

/// <summary>Directorio de usuarios en memoria (simula las cuentas de Odoo).</summary>
public class FakeUserDirectory : IUserDirectory
{
    public List<(DirectoryUser User, string Password)> Accounts { get; } =
    [
        (new DirectoryUser(6, "Ana Administradora", "admin.pos@posodoo.local", PosRole.Manager), "ana"),
        (new DirectoryUser(7, "Carlos Cajero", "cajero1@posodoo.local", PosRole.Cashier), "carlos"),
        (new DirectoryUser(8, "Contador sin POS", "contador@posodoo.local", null), "conta")
    ];

    public Task<DirectoryUser?> Authenticate(string login, string password, CancellationToken ct = default) =>
        Task.FromResult(Accounts.Where(a => a.User.Login == login && a.Password == password)
            .Select(a => a.User).FirstOrDefault());

    /// <summary>Ids de cuentas archivadas (bloqueadas) por el administrador en Odoo.</summary>
    public HashSet<int> Blocked { get; } = [];

    public Task<PosRole?> GetCurrentRole(int userId, CancellationToken ct = default) =>
        Task.FromResult(Blocked.Contains(userId) ? null : Accounts.FirstOrDefault(a => a.User.UserId == userId).User?.Role);

    public Task<IReadOnlyList<DirectoryUser>> GetPosUsers(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DirectoryUser>>(Accounts.Select(a => a.User).Where(u => u.Role is not null).ToList());
}
