using PosOdoo.Application.Exceptions;
using PosOdoo.Application.Security;
using PosOdoo.Application.Validation;

namespace PosOdoo.Application.Admin;

/// <summary>
/// Tareas del administrador que antes se hacían solo en Odoo: crear usuarios, cambiar su rol,
/// bloquearlos/activarlos y asignarlos a una caja. Solo el administrador puede usarlas.
/// </summary>
public class UserAdminService(IAdminGateway gateway, ICurrentUser currentUser)
{
    public const int PasswordMinLength = 8;

    public async Task<IReadOnlyList<AdminUserDto>> ListUsers(CancellationToken ct = default)
    {
        EnsureManager();
        return await gateway.ListUsers(ct);
    }

    public async Task<IReadOnlyList<AdminCajaDto>> ListCajas(CancellationToken ct = default)
    {
        EnsureManager();
        return await gateway.ListCajas(ct);
    }

    public const int MaxCajas = 20;
    public const int CajaNameMin = 3;
    public const int CajaNameMax = 30;

    public async Task<int> CreateCaja(CreateCajaRequest request, CancellationToken ct = default)
    {
        EnsureManager();
        string name = System.Text.RegularExpressions.Regex.Replace((request.Name ?? "").Trim(), @"\s+", " ");
        if (name.Length < CajaNameMin || name.Length > CajaNameMax
            || !name.All(c => char.IsLetterOrDigit(c) || c == ' ') || TextRules.HasRepeatedRun(name, 4))
            throw new ValidationException("name", $"El nombre de la caja debe tener entre {CajaNameMin} y {CajaNameMax} caracteres: letras, números y espacios.");
        if (await gateway.CajaNameExists(name, ct))
            throw new ValidationException("name", "Ya existe una caja con ese nombre.");
        if ((await gateway.ListCajas(ct)).Count >= MaxCajas)
            throw new ValidationException("name", $"Se alcanzó el máximo de {MaxCajas} cajas.");
        return await gateway.CreateCaja(name, currentUser.UserId, ct);
    }

    public async Task UpdateUser(int userId, UpdateUserRequest request, CancellationToken ct = default)
    {
        EnsureManager();
        List<ValidationError> errors = [];
        string name = (request.Name ?? "").Trim();
        if (name.Length < TextRules.PersonNameMinLength || name.Length > TextRules.PersonNameMaxLength
            || !TextRules.IsPersonOrCompanyName(name) || TextRules.HasRepeatedRun(name, 4))
            errors.Add(new("name", $"El nombre debe tener entre {TextRules.PersonNameMinLength} y {TextRules.PersonNameMaxLength} caracteres, solo letras, números y . , & ' -."));
        string? password = string.IsNullOrEmpty(request.Password) ? null : request.Password;
        if (password is not null && (password.Length < PasswordMinLength || password.Length > TextRules.PasswordMaxLength || password.Any(char.IsWhiteSpace)))
            errors.Add(new("password", $"La contraseña debe tener entre {PasswordMinLength} y {TextRules.PasswordMaxLength} caracteres, sin espacios."));
        if (errors.Count > 0) throw new ValidationException(errors);

        if (password is not null)
        {
            var target = (await gateway.ListUsers(ct)).FirstOrDefault(u => u.Id == userId)
                ?? throw new NotFoundException("El usuario no existe.");
            if (target.Role != PosRoleNames.Cashier)
                throw new ValidationException("password",
                    "Solo puede cambiar la contraseña de un cajero. Cada administrador cambia la suya en «Mi perfil».");
        }
        await gateway.UpdateUser(userId, name, password, ct);
    }

    public async Task CloseCaja(int cajaId, CancellationToken ct = default)
    {
        EnsureManager();
        var caja = (await gateway.ListCajas(ct)).FirstOrDefault(c => c.Id == cajaId) ?? throw new NotFoundException("La caja no existe.");
        if (!caja.IsOpen)
            throw new ValidationException("id", $"La caja «{caja.Name}» ya está cerrada.");
        await gateway.CloseCaja(cajaId, ct);
    }

    public async Task OpenCaja(int cajaId, CancellationToken ct = default)
    {
        EnsureManager();
        var caja = (await gateway.ListCajas(ct)).FirstOrDefault(c => c.Id == cajaId) ?? throw new NotFoundException("La caja no existe.");
        if (caja.IsOpen)
            throw new ValidationException("id", $"La caja «{caja.Name}» ya está abierta.");
        await gateway.OpenCaja(cajaId, currentUser.UserId, ct);
    }

    public async Task DeleteCaja(int cajaId, CancellationToken ct = default)
    {
        EnsureManager();
        var cajas = await gateway.ListCajas(ct);
        var caja = cajas.FirstOrDefault(c => c.Id == cajaId) ?? throw new NotFoundException("La caja no existe.");
        if (caja.Cashiers.Count > 0)
            throw new ValidationException("id", $"La caja «{caja.Name}» tiene cajeros asignados ({string.Join(", ", caja.Cashiers)}). Reasígnelos antes de eliminarla.");
        if (cajas.Count <= 1)
            throw new ValidationException("id", "Debe quedar al menos una caja.");
        await gateway.DeleteCaja(cajaId, ct);
    }

    public async Task<int> CreateUser(CreateUserRequest request, CancellationToken ct = default)
    {
        EnsureManager();
        List<ValidationError> errors = [];

        string name = (request.Name ?? "").Trim();
        if (name.Length < TextRules.PersonNameMinLength || name.Length > TextRules.PersonNameMaxLength
            || !TextRules.IsPersonOrCompanyName(name) || TextRules.HasRepeatedRun(name, 4))
            errors.Add(new("name", $"El nombre debe tener entre {TextRules.PersonNameMinLength} y {TextRules.PersonNameMaxLength} caracteres, solo letras, números y . , & ' -."));

        string login = (request.Login ?? "").Trim().ToLowerInvariant();
        if (!TextRules.IsEmail(login))
            errors.Add(new("login", "Ingrese un correo válido (letras, números y . _ -), máximo 50 caracteres."));

        string password = request.Password ?? "";
        if (password.Length < PasswordMinLength || password.Length > TextRules.PasswordMaxLength || password.Any(char.IsWhiteSpace))
            errors.Add(new("password", $"La contraseña debe tener entre {PasswordMinLength} y {TextRules.PasswordMaxLength} caracteres, sin espacios."));

        var role = ParseRole(request.Role, errors);
        if (errors.Count > 0) throw new ValidationException(errors);

        if (await gateway.LoginExists(login, ct))
            throw new ValidationException("login", "Ya existe un usuario con ese correo.");
        if (request.CajaId is int cajaId && !await gateway.CajaExists(cajaId, ct))
            throw new ValidationException("cajaId", "La caja elegida no existe.");

        int id = await gateway.CreateUser(name, login, password, role!.Value, ct);
        if (request.CajaId is not null && role == PosRole.Cashier)
            await gateway.AssignCaja(id, request.CajaId, ct);
        return id;
    }

    public async Task SetRole(int userId, SetRoleRequest request, CancellationToken ct = default)
    {
        EnsureManager();
        List<ValidationError> errors = [];
        var role = ParseRole(request.Role, errors);
        if (errors.Count > 0) throw new ValidationException(errors);
        if (userId == currentUser.UserId && role != PosRole.Manager)
            throw new ValidationException("role", "No puede quitarse a sí mismo el rol de administrador.");
        await gateway.SetRole(userId, role!.Value, ct);
    }

    public async Task SetActive(int userId, SetActiveRequest request, CancellationToken ct = default)
    {
        EnsureManager();
        if (userId == currentUser.UserId && !request.Active)
            throw new ValidationException("active", "No puede bloquear su propia cuenta.");
        await gateway.SetActive(userId, request.Active, ct);
    }

    public async Task AssignCaja(int userId, AssignCajaRequest request, CancellationToken ct = default)
    {
        EnsureManager();
        if (request.CajaId is int cajaId && !await gateway.CajaExists(cajaId, ct))
            throw new ValidationException("cajaId", "La caja elegida no existe.");
        await gateway.AssignCaja(userId, request.CajaId, ct);
    }

    void EnsureManager()
    {
        if (!currentUser.IsManager)
            throw new ForbiddenException("Solo el administrador puede realizar esta operación.");
    }

    static PosRole? ParseRole(string? text, List<ValidationError> errors)
    {
        if (text == PosRoleNames.Manager) return PosRole.Manager;
        if (text == PosRoleNames.Cashier) return PosRole.Cashier;
        errors.Add(new("role", $"El rol debe ser \"{PosRoleNames.Cashier}\" o \"{PosRoleNames.Manager}\"."));
        return null;
    }
}
