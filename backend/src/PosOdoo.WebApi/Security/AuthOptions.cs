namespace PosOdoo.WebApi.Security;

public class OperatorAccount
{
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
}

/// <summary>
/// Configuración de autenticación del operador del POS. SecurityKey y las contraseñas
/// van en user-secrets, nunca en appsettings.json (RNF-09).
/// </summary>
public class AuthOptions
{
    public const string SectionKey = "Auth";

    public string Issuer { get; set; } = "PosOdoo.WebApi";
    public string Audience { get; set; } = "PosOdoo.Frontend";
    public string SecurityKey { get; set; } = "";
    public int ExpirationMinutes { get; set; } = 480;
    public List<OperatorAccount> Operators { get; set; } = [];
}

public record LoginDto(string UserName, string Password);

public record TokenDto(string AccessToken, DateTime ExpiresAtUtc, string UserName);
