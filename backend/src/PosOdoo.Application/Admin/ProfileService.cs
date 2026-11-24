using PosOdoo.Application.Exceptions;
using PosOdoo.Application.Security;
using PosOdoo.Application.Validation;

namespace PosOdoo.Application.Admin;

/// <summary>
/// "Mi perfil": cada persona (cajero o administrador) cambia su propio nombre, su correo de acceso y su contraseña.
/// Siempre exige la contraseña actual, aunque la sesión ya esté abierta.
/// </summary>
public class ProfileService(IAdminGateway gateway, IUserDirectory directory, ICurrentUser currentUser)
{
    public async Task<ProfileDto> Get(CancellationToken ct = default) =>
        await gateway.GetProfile(currentUser.UserId, ct) ?? throw new NotFoundException("El usuario no existe.");

    public async Task Update(UpdateProfileRequest request, CancellationToken ct = default)
    {
        List<ValidationError> errors = [];

        string name = (request.Name ?? "").Trim();
        if (name.Length < TextRules.PersonNameMinLength || name.Length > TextRules.PersonNameMaxLength
            || !TextRules.IsPersonOrCompanyName(name) || TextRules.HasRepeatedRun(name, 4))
            errors.Add(new("name", $"El nombre debe tener entre {TextRules.PersonNameMinLength} y {TextRules.PersonNameMaxLength} caracteres, solo letras, números y . , & ' -."));

        string login = (request.Login ?? "").Trim().ToLowerInvariant();
        if (!TextRules.IsEmail(login))
            errors.Add(new("login", "Ingrese un correo válido (letras, números y . _ -), máximo 50 caracteres."));

        string current = request.CurrentPassword ?? "";
        if (current.Length == 0)
            errors.Add(new("currentPassword", "Ingrese su contraseña actual para confirmar los cambios."));
        else if (current.Length > TextRules.PasswordMaxLength)
            errors.Add(new("currentPassword", $"La contraseña admite como máximo {TextRules.PasswordMaxLength} caracteres."));

        string? newPassword = string.IsNullOrEmpty(request.NewPassword) ? null : request.NewPassword;
        if (newPassword is not null)
        {
            if (newPassword.Length < UserAdminService.PasswordMinLength || newPassword.Length > TextRules.PasswordMaxLength
                || newPassword.Any(char.IsWhiteSpace))
                errors.Add(new("newPassword", $"La contraseña nueva debe tener entre {UserAdminService.PasswordMinLength} y {TextRules.PasswordMaxLength} caracteres, sin espacios."));
            else if (newPassword == current)
                errors.Add(new("newPassword", "La contraseña nueva debe ser distinta de la actual."));
        }
        if (errors.Count > 0) throw new ValidationException(errors);

        var profile = await gateway.GetProfile(currentUser.UserId, ct) ?? throw new NotFoundException("El usuario no existe.");
        var verified = await directory.Authenticate(profile.Login, current, ct);
        if (verified is null || verified.UserId != currentUser.UserId)
            throw new ValidationException("currentPassword", "La contraseña actual no es correcta.");

        if (!string.Equals(login, profile.Login, StringComparison.OrdinalIgnoreCase) && await gateway.LoginExists(login, ct))
            throw new ValidationException("login", "Ya existe un usuario con ese correo.");

        await gateway.UpdateProfile(currentUser.UserId, name, login, newPassword, ct);
    }
}
