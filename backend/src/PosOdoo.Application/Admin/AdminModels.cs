namespace PosOdoo.Application.Admin;

/// <summary>Usuario interno de Odoo tal como lo ve el administrador. Role es null si no tiene acceso al POS.</summary>
public record AdminUserDto(int Id, string Name, string Login, string? Role, bool Active, int? CajaId, string? CajaName);

/// <param name="IsOpen">La caja tiene una sesión abierta: sus cajeros pueden vender.</param>
public record AdminCajaDto(int Id, string Name, IReadOnlyList<string> Cashiers, bool IsOpen = true);

public record CreateUserRequest(string? Name, string? Login, string? Password, string? Role, int? CajaId);

public record CreateCajaRequest(string? Name);

public record UpdateUserRequest(string? Name, string? Password);

public record ProfileDto(string Name, string Login);

public record UpdateProfileRequest(string? Name, string? Login, string? CurrentPassword, string? NewPassword);

public record SetRoleRequest(string? Role);

public record SetActiveRequest(bool Active);

public record AssignCajaRequest(int? CajaId);
