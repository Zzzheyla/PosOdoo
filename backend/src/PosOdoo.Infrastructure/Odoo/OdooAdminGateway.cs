using System.Text.Json;
using PosOdoo.Application.Admin;
using PosOdoo.Application.Security;

namespace PosOdoo.Infrastructure.Odoo;

/// <summary>
/// Tareas del administrador sobre Odoo (JSON-2): usuarios, roles y asignación de cajas.
/// La API key de integración necesita los permisos que concede odoo/setup/cajas.py.
/// </summary>
public class OdooAdminGateway(OdooJson2Client client) : IAdminGateway
{
    static readonly object[] NoArchived = [];
    static readonly object ActiveTestOff = new { active_test = false };

    // Ids de los grupos de Odoo (no cambian mientras la base exista).
    static (int Internal, int PosUser, int PosManager)? _groups;

    async Task<(int Internal, int PosUser, int PosManager)> Groups(CancellationToken ct)
    {
        if (_groups is { } cached) return cached;
        var rows = await client.Call("ir.model.data", "search_read", new
        {
            domain = new object[]
            {
                "|",
                "&", new object[] { "module", "=", "base" }, new object[] { "name", "=", "group_user" },
                "&", new object[] { "module", "=", "point_of_sale" },
                     new object[] { "name", "in", new[] { "group_pos_user", "group_pos_manager" } }
            },
            fields = new[] { "name", "res_id" }
        }, ct);
        int Id(string name) => rows.EnumerateArray().First(r => r.GetText("name") == name).GetInt("res_id");
        var groups = (Id("group_user"), Id("group_pos_user"), Id("group_pos_manager"));
        _groups = groups;
        return groups;
    }

    public async Task<IReadOnlyList<AdminUserDto>> ListUsers(CancellationToken ct = default)
    {
        var (_, posUser, posManager) = await Groups(ct);
        int integrationUid = (await client.Call("res.users", "context_get", new { }, ct)).GetInt("uid");

        var users = await client.Call("res.users", "search_read", new
        {
            // __system__ es OdooBot, un usuario interno de Odoo que no es una persona.
            domain = new object[] { new object[] { "share", "=", false }, new object[] { "login", "!=", "__system__" } },
            fields = new[] { "id", "name", "login", "active", "group_ids" },
            order = "name asc",
            context = ActiveTestOff
        }, ct);
        var cajas = await Cajas(ct);

        List<AdminUserDto> result = [];
        foreach (var u in users.EnumerateArray())
        {
            int id = u.GetInt("id");
            if (id == integrationUid) continue; // dueño de la API key: no es una persona
            var groups = u.GetIds("group_ids");
            string? role = groups.Contains(posManager) ? PosRoleNames.Manager
                         : groups.Contains(posUser) ? PosRoleNames.Cashier : null;
            var caja = cajas.Where(c => c.Cashiers.Contains(id)).Select(c => ((int Id, string Name)?)(c.Id, c.Name)).FirstOrDefault();
            result.Add(new AdminUserDto(id, u.GetText("name") ?? "", u.GetText("login") ?? "", role,
                u.GetBool("active"), caja?.Id, caja?.Name));
        }
        return result;
    }

    public async Task<IReadOnlyList<AdminCajaDto>> ListCajas(CancellationToken ct = default)
    {
        var cajas = await Cajas(ct);
        var users = await client.Call("res.users", "search_read", new
        {
            domain = new object[] { new object[] { "share", "=", false } },
            fields = new[] { "id", "name" },
            context = ActiveTestOff
        }, ct);
        var names = users.EnumerateArray().ToDictionary(u => u.GetInt("id"), u => u.GetText("name") ?? "");
        return cajas.Select(c => new AdminCajaDto(c.Id, c.Name,
            c.Cashiers.Select(id => names.GetValueOrDefault(id, $"Usuario {id}")).ToList())).ToList();
    }

    public async Task<bool> LoginExists(string login, CancellationToken ct = default) =>
        (await client.Call("res.users", "search_count", new
        {
            domain = new object[] { new object[] { "login", "=", login } },
            context = ActiveTestOff
        }, ct)).GetInt32() > 0;

    public async Task<bool> CajaExists(int cajaId, CancellationToken ct = default) =>
        (await client.Call("pos.config", "search_count", new
        {
            domain = new object[] { new object[] { "id", "=", cajaId } }
        }, ct)).GetInt32() > 0;

    public async Task<int> CreateUser(string name, string login, string password, PosRole role, CancellationToken ct = default)
    {
        var (internalGroup, posUser, posManager) = await Groups(ct);
        int[] groups = role == PosRole.Manager ? [internalGroup, posUser, posManager] : [internalGroup, posUser];
        var ids = await client.Call("res.users", "create", new
        {
            vals_list = new[]
            {
                new Dictionary<string, object>
                {
                    ["name"] = name, ["login"] = login, ["password"] = password,
                    ["group_ids"] = new object[] { new object[] { 6, 0, groups } }
                }
            }
        }, ct);
        return ids.EnumerateArray().First().GetInt32();
    }

    public async Task SetRole(int userId, PosRole role, CancellationToken ct = default)
    {
        var (internalGroup, posUser, posManager) = await Groups(ct);
        object[] commands = role == PosRole.Manager
            ? [new[] { 4, internalGroup }, new[] { 4, posUser }, new[] { 4, posManager }]
            : [new[] { 4, internalGroup }, new[] { 4, posUser }, new[] { 3, posManager }];
        await client.Call("res.users", "write", new { ids = new[] { userId }, vals = new { group_ids = commands } }, ct);
    }

    public async Task SetActive(int userId, bool active, CancellationToken ct = default) =>
        await client.Call("res.users", "write",
            new { ids = new[] { userId }, vals = new { active }, context = ActiveTestOff }, ct);

    public async Task AssignCaja(int userId, int? cajaId, CancellationToken ct = default)
    {
        // Un usuario trabaja en una sola caja: se le quita de las demás antes de asignar la nueva.
        var current = await client.Call("pos.config", "search", new
        {
            domain = new object[] { new object[] { "x_cajero_ids", "in", new[] { userId } } }
        }, ct);
        int[] ids = current.EnumerateArray().Select(e => e.GetInt32()).ToArray();
        if (ids.Length > 0)
            await client.Call("pos.config", "write",
                new { ids, vals = new { x_cajero_ids = new object[] { new[] { 3, userId } } } }, ct);
        if (cajaId is int target)
            await client.Call("pos.config", "write",
                new { ids = new[] { target }, vals = new { x_cajero_ids = new object[] { new[] { 4, userId } } } }, ct);
    }

    async Task<List<(int Id, string Name, IReadOnlyList<int> Cashiers)>> Cajas(CancellationToken ct)
    {
        var rows = await client.Call("pos.config", "search_read", new
        {
            domain = NoArchived,
            fields = new[] { "id", "name", "x_cajero_ids" },
            order = "id asc"
        }, ct);
        return rows.EnumerateArray()
            .Select(r => (r.GetInt("id"), r.GetText("name") ?? "", r.GetIds("x_cajero_ids"))).ToList();
    }
}
