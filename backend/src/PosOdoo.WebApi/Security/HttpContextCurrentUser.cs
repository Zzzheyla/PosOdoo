using System.Security.Claims;
using PosOdoo.Application.Security;

namespace PosOdoo.WebApi.Security;

/// <summary>Implementa ICurrentUser leyendo los claims del JWT de la petición (como UserService en NorthWind).</summary>
internal class HttpContextCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    ClaimsPrincipal User => accessor.HttpContext?.User
        ?? throw new UnauthorizedAccessException("No hay un usuario autenticado.");

    public int UserId => int.TryParse(User.FindFirstValue(PosClaims.UserId), out int id) && id > 0
        ? id
        : throw new UnauthorizedAccessException("El token no identifica al usuario.");

    public string Name => User.FindFirstValue(ClaimTypes.Name) ?? "";

    public PosRole Role => Enum.TryParse<PosRole>(User.FindFirstValue(ClaimTypes.Role), out var role)
        ? role
        : PosRole.Cashier;
}

internal static class SecurityDependencyContainer
{
    public static IServiceCollection AddSecurityServices(this IServiceCollection services, Action<AuthOptions> configure)
    {
        services.Configure(configure);
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();
        services.AddSingleton<JwtTokenFactory>();
        return services;
    }
}
