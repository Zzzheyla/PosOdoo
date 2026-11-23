namespace PosOdoo.Application.UseCases.Login;

public interface ILoginInputPort
{
    Task Handle(LoginDto dto, CancellationToken ct = default);
}

/// <summary>El Presenter decide cómo representar la sesión (en WebApi: un JWT).</summary>
public interface ILoginOutputPort
{
    Task Handle(DirectoryUser user, PosRole role);
}

/// <summary>
/// Identificación del operador contra las cuentas de Odoo. Solo entra quien tenga una cuenta activa
/// creada por el administrador y un rol de Punto de venta.
/// </summary>
internal class LoginInteractor(IUserDirectory directory, ILoginOutputPort outputPort) : ILoginInputPort
{
    public async Task Handle(LoginDto dto, CancellationToken ct = default)
    {
        string login = (dto.Login ?? "").Trim();
        var errors = new List<ValidationError>();
        if (login.Length == 0)
            errors.Add(new("login", "Ingrese su correo."));
        else if (login.Length > TextRules.EmailMaxLength)
            errors.Add(new("login", $"El correo admite como máximo {TextRules.EmailMaxLength} caracteres."));
        else if (!TextRules.IsEmail(login))
            errors.Add(new("login", "Ingrese un correo válido, por ejemplo ana@empresa.com."));
        if (string.IsNullOrEmpty(dto.Password))
            errors.Add(new("password", "Ingrese su contraseña."));
        else if (dto.Password.Length > TextRules.PasswordMaxLength)
            errors.Add(new("password", $"La contraseña admite como máximo {TextRules.PasswordMaxLength} caracteres."));
        if (errors.Count > 0) throw new ValidationException(errors);

        var user = await directory.Authenticate(login, dto.Password!, ct)
            ?? throw new AuthenticationFailedException("Correo o contraseña incorrectos, o la cuenta está desactivada.");

        if (user.Role is not PosRole role)
            throw new ForbiddenException(
                "Su cuenta no tiene permiso para usar el punto de venta. Solicite acceso al administrador.");

        await outputPort.Handle(user, role);
    }
}
