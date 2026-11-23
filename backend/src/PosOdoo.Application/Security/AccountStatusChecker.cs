namespace PosOdoo.Application.Security;

public enum AccountStatus
{
    /// <summary>La cuenta sigue activa en Odoo y con el mismo rol del token.</summary>
    Active,
    /// <summary>El administrador archivó la cuenta en Odoo o le quitó el acceso al POS.</summary>
    Blocked,
    /// <summary>El rol cambió en Odoo (por ejemplo, de Administrador a Cajero): hay que volver a entrar.</summary>
    RoleChanged
}

/// <summary>
/// Comprueba en cada petición que la cuenta del token siga habilitada en Odoo.
/// Odoo es el dueño de los usuarios: si el administrador bloquea a alguien allí,
/// la API deja de aceptar su sesión aunque el token todavía no haya vencido.
/// </summary>
public class AccountStatusChecker(IUserDirectory directory)
{
    public async Task<AccountStatus> Check(int userId, PosRole tokenRole, CancellationToken ct = default)
    {
        var current = await directory.GetCurrentRole(userId, ct);
        if (current is not PosRole role) return AccountStatus.Blocked;
        return role == tokenRole ? AccountStatus.Active : AccountStatus.RoleChanged;
    }
}
