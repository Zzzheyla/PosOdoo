using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PosOdoo.Application.Gateways;
using PosOdoo.Application.Security;

namespace PosOdoo.Infrastructure.Odoo;

/// <summary>
/// Directorio de usuarios respaldado por Odoo:
/// 1) valida usuario y contraseña con /web/session/authenticate (Odoo comprueba que la cuenta exista y esté activa);
/// 2) lee el rol con res.users.has_group usando la API key de integración.
/// La contraseña nunca se guarda ni se registra en el log.
/// </summary>
public class OdooUserDirectory(
    HttpClient http,
    OdooJson2Client json2,
    IOptions<OdooOptions> options,
    ILogger<OdooUserDirectory> logger) : IUserDirectory
{
    const string ManagerGroup = "point_of_sale.group_pos_manager";
    const string UserGroup = "point_of_sale.group_pos_user";

    public async Task<DirectoryUser?> Authenticate(string login, string password, CancellationToken ct = default)
    {
        var body = new
        {
            jsonrpc = "2.0",
            method = "call",
            @params = new { db = options.Value.Database, login, password }
        };

        JsonElement root;
        try
        {
            using var response = await http.PostAsJsonAsync("web/session/authenticate", body, ct);
            if (!response.IsSuccessStatusCode)
                throw new ErpRejectedException("Odoo no pudo validar las credenciales.", (int)response.StatusCode);
            root = (await response.Content.ReadFromJsonAsync<JsonElement>(ct)).Clone();
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new ErpUnavailableException("Odoo no respondió a tiempo.", requestMayHaveBeenProcessed: false, ex);
        }
        catch (HttpRequestException ex)
        {
            throw new ErpUnavailableException("No fue posible comunicarse con Odoo.", requestMayHaveBeenProcessed: false, ex);
        }

        if (root.TryGetProperty("error", out var error))
        {
            string name = error.TryGetProperty("data", out var data) ? data.GetText("name") ?? "" : "";
            if (name.EndsWith("AccessDenied")) return null;
            logger.LogWarning("Odoo respondió un error al autenticar: {Name}", name);
            throw new ErpRejectedException("Odoo no pudo validar las credenciales.");
        }

        if (!root.TryGetProperty("result", out var result) || !result.TryGetProperty("uid", out var uidElement)
            || uidElement.ValueKind != JsonValueKind.Number)
            return null;

        int uid = uidElement.GetInt32();
        if (!result.GetBool("is_internal_user")) return null;

        return await ReadUser(uid, ct);
    }

    public async Task<IReadOnlyList<DirectoryUser>> GetPosUsers(CancellationToken ct = default)
    {
        var rows = await json2.Call("res.users", "search_read", new
        {
            domain = new object[] { new object[] { "share", "=", false }, new object[] { "active", "=", true } },
            fields = new[] { "id", "name", "login" },
            order = "name asc"
        }, ct);

        // El usuario de integración (dueño de la API key) no es un cajero: no se lista.
        int integrationUid = (await json2.Call("res.users", "context_get", new { }, ct)).GetInt("uid");

        List<DirectoryUser> users = [];
        foreach (var row in rows.EnumerateArray())
        {
            if (row.GetInt("id") == integrationUid) continue;
            var role = await GetRole(row.GetInt("id"), ct);
            if (role is not null)
                users.Add(new DirectoryUser(row.GetInt("id"), row.GetText("name") ?? "", row.GetText("login") ?? "", role));
        }
        return users;
    }

    public async Task<PosRole?> GetCurrentRole(int userId, CancellationToken ct = default)
    {
        // search_count no cuenta registros archivados: una cuenta bloqueada en Odoo devuelve 0.
        var count = await json2.Call("res.users", "search_count", new
        {
            domain = new object[] { new object[] { "id", "=", userId }, new object[] { "active", "=", true } }
        }, ct);
        return count.GetInt32() == 0 ? null : await GetRole(userId, ct);
    }

    async Task<DirectoryUser?> ReadUser(int uid, CancellationToken ct)
    {
        var rows = await json2.Call("res.users", "search_read", new
        {
            domain = new object[] { new object[] { "id", "=", uid } },
            fields = new[] { "id", "name", "login" }
        }, ct);
        var row = rows.EnumerateArray().FirstOrDefault();
        if (row.ValueKind != JsonValueKind.Object) return null;

        return new DirectoryUser(uid, row.GetText("name") ?? "", row.GetText("login") ?? "", await GetRole(uid, ct));
    }

    async Task<PosRole?> GetRole(int uid, CancellationToken ct)
    {
        if (await HasGroup(uid, ManagerGroup, ct)) return PosRole.Manager;
        if (await HasGroup(uid, UserGroup, ct)) return PosRole.Cashier;
        return null;
    }

    async Task<bool> HasGroup(int uid, string group, CancellationToken ct) =>
        (await json2.Call("res.users", "has_group", new { ids = new[] { uid }, group_ext_id = group }, ct))
            .ValueKind == JsonValueKind.True;
}
