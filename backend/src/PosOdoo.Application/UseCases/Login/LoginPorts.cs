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
        if (login.Length == 0 || string.IsNullOrEmpty(dto.Password))
            throw new ValidationException("login", "Ingrese su correo y su contraseña.");
        if (login.Length > 100 || dto.Password.Length > 200)
            throw new ValidationException("login", "Las credenciales superan la longitud permitida.");

        var user = await directory.Authenticate(login, dto.Password, ct)
            ?? throw new AuthenticationFailedException("Correo o contraseña incorrectos, o la cuenta está desactivada.");

        if (user.Role is not PosRole role)
            throw new ForbiddenException(
                "Su cuenta no tiene permiso para usar el punto de venta. Solicite acceso al administrador.");

        await outputPort.Handle(user, role);
    }
}
