using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace PosOdoo.WebApi.Security;

/// <summary>
/// Identificación del operador (POST /api/auth/login). Emite un JWT para el frontend.
/// La API key de Odoo nunca sale del backend.
/// </summary>
public class OperatorAuthenticator(IOptions<AuthOptions> options)
{
    public TokenDto? Authenticate(string? userName, string? password)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrEmpty(password)) return null;

        var account = settings.Operators.FirstOrDefault(o =>
            string.Equals(o.UserName, userName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (account is null || string.IsNullOrEmpty(account.Password) ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(account.Password), Encoding.UTF8.GetBytes(password)))
            return null;

        var expires = DateTime.UtcNow.AddMinutes(settings.ExpirationMinutes);
        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: [new Claim(ClaimTypes.Name, account.UserName), new Claim(JwtRegisteredClaimNames.Sub, account.UserName)],
            expires: expires,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SecurityKey.PadRight(32, '_'))),
                SecurityAlgorithms.HmacSha256));

        return new TokenDto(new JwtSecurityTokenHandler().WriteToken(token), expires, account.UserName);
    }
}

internal static class SecurityDependencyContainer
{
    public static IServiceCollection AddSecurityServices(this IServiceCollection services, Action<AuthOptions> configure)
    {
        services.Configure(configure);
        services.AddSingleton<OperatorAuthenticator>();
        return services;
    }
}
