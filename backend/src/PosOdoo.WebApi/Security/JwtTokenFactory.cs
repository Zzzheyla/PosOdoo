using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PosOdoo.Application.Security;

namespace PosOdoo.WebApi.Security;

/// <summary>Emite el JWT con el id de usuario de Odoo, su nombre y su rol del POS.</summary>
public class JwtTokenFactory(IOptions<AuthOptions> options)
{
    public TokenDto Create(DirectoryUser user, PosRole role)
    {
        var settings = options.Value;
        var expires = DateTime.UtcNow.AddMinutes(settings.ExpirationMinutes);
        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, user.Login),
            new(PosClaims.UserId, user.UserId.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, role.ToString())
        ];

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: new SigningCredentials(SigningKey(settings), SecurityAlgorithms.HmacSha256));

        return new TokenDto(new JwtSecurityTokenHandler().WriteToken(token), expires,
            user.UserId, user.Login, user.Name, role.ToName());
    }

    public static SymmetricSecurityKey SigningKey(AuthOptions settings) =>
        new(Encoding.UTF8.GetBytes(settings.SecurityKey.PadRight(32, '_')));
}
