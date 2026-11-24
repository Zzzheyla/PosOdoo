using PosOdoo.Application.Security;

namespace PosOdoo.Application.Admin;

/// <summary>Puerto hacia Odoo para las tareas del administrador (usuarios y cajas).</summary>
public interface IAdminGateway
{
    Task<IReadOnlyList<AdminUserDto>> ListUsers(CancellationToken ct = default);
    Task<IReadOnlyList<AdminCajaDto>> ListCajas(CancellationToken ct = default);
    Task<bool> LoginExists(string login, CancellationToken ct = default);
    Task<bool> CajaExists(int cajaId, CancellationToken ct = default);
    Task<bool> CajaNameExists(string name, CancellationToken ct = default);
    /// <summary>Crea la caja con su efectivo propio y le abre la sesión a nombre de openedByUserId.</summary>
    Task<int> CreateCaja(string name, int openedByUserId, CancellationToken ct = default);
    Task<int> CreateUser(string name, string login, string password, PosRole role, CancellationToken ct = default);
    Task<ProfileDto?> GetProfile(int userId, CancellationToken ct = default);
    Task UpdateProfile(int userId, string name, string login, string? newPassword, CancellationToken ct = default);
    Task UpdateUser(int userId, string name, string? password, CancellationToken ct = default);
    /// <summary>Cierra las sesiones abiertas de la caja y la archiva (las ventas ya hechas se conservan).</summary>
    /// <summary>Cierra la sesión abierta de la caja (sus ventas pasan a Contabilizada).</summary>
    Task CloseCaja(int cajaId, CancellationToken ct = default);
    /// <summary>Abre una sesión nueva en la caja para que sus cajeros puedan vender.</summary>
    Task OpenCaja(int cajaId, int openedByUserId, CancellationToken ct = default);
    Task DeleteCaja(int cajaId, CancellationToken ct = default);
    Task SetRole(int userId, PosRole role, CancellationToken ct = default);
    Task SetActive(int userId, bool active, CancellationToken ct = default);
    /// <summary>Deja al usuario en una sola caja (o sin caja si cajaId es null).</summary>
    Task AssignCaja(int userId, int? cajaId, CancellationToken ct = default);
}
