namespace PosOdoo.Application.Security;

/// <summary>Usuario del ERP con su rol en el POS (null si no tiene permiso de Punto de venta).</summary>
public record DirectoryUser(int UserId, string Name, string Login, PosRole? Role);

/// <summary>
/// Puerto hacia el directorio de usuarios (Odoo). Las cuentas las crea y desactiva el administrador en Odoo;
/// la API no guarda usuarios ni contraseñas propias.
/// </summary>
public interface IUserDirectory
{
    /// <summary>Valida usuario y contraseña. Devuelve null si las credenciales no son válidas.</summary>
    Task<DirectoryUser?> Authenticate(string login, string password, CancellationToken ct = default);

    /// <summary>Usuarios internos con algún rol de Punto de venta.</summary>
    Task<IReadOnlyList<DirectoryUser>> GetPosUsers(CancellationToken ct = default);

    /// <summary>
    /// Rol vigente de la cuenta en Odoo. Devuelve null si el administrador la archivó (bloqueó)
    /// o le quitó el acceso al Punto de venta.
    /// </summary>
    Task<PosRole?> GetCurrentRole(int userId, CancellationToken ct = default);
}
