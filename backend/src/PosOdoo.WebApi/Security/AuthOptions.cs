namespace PosOdoo.WebApi.Security;

/// <summary>
/// Configuración del JWT que la API entrega al frontend. SecurityKey va en user-secrets (RNF-09).
/// Los usuarios NO se configuran aquí: son las cuentas de Odoo que crea el administrador.
/// </summary>
public class AuthOptions
{
    public const string SectionKey = "Auth";

    public string Issuer { get; set; } = "PosOdoo.WebApi";
    public string Audience { get; set; } = "PosOdoo.Frontend";
    public string SecurityKey { get; set; } = "";
    public int ExpirationMinutes { get; set; } = 480;
}

public record TokenDto(string AccessToken, DateTime ExpiresAtUtc, int UserId, string UserName, string DisplayName, string Role);

public static class PosClaims
{
    public const string UserId = "uid";
    public const string ManagerPolicy = "PosManager";
}
