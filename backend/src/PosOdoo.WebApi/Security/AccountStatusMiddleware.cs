using System.Security.Claims;
using Microsoft.Extensions.Caching.Memory;
using PosOdoo.Application.Security;

namespace PosOdoo.WebApi.Security;

/// <summary>
/// Se ejecuta después de validar el JWT. Si el administrador bloqueó la cuenta en Odoo
/// (Ajustes → Usuarios → Archivar) o le cambió el rol, responde 401 y el frontend cierra la sesión.
/// El resultado se guarda unos segundos para no consultar Odoo en cada petición.
/// </summary>
internal class AccountStatusMiddleware(RequestDelegate next, IMemoryCache cache, ILogger<AccountStatusMiddleware> logger)
{
    public static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(15);

    public async Task InvokeAsync(HttpContext context, AccountStatusChecker checker)
    {
        var user = context.User;
        if (user.Identity?.IsAuthenticated == true
            && int.TryParse(user.FindFirstValue(PosClaims.UserId), out int userId)
            && Enum.TryParse<PosRole>(user.FindFirstValue(ClaimTypes.Role), out var tokenRole))
        {
            AccountStatus status;
            try
            {
                status = await cache.GetOrCreateAsync($"pos-account:{userId}:{tokenRole}", entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = CheckInterval;
                    return checker.Check(userId, tokenRole, context.RequestAborted);
                });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Si Odoo no responde, la operación misma informará el error; no se expulsa al usuario por eso.
                logger.LogWarning(ex, "No se pudo comprobar el estado de la cuenta {UserId} en Odoo", userId);
                status = AccountStatus.Active;
            }

            if (status != AccountStatus.Active)
            {
                string detail = status == AccountStatus.Blocked
                    ? "Su cuenta fue bloqueada en Odoo o ya no tiene acceso al punto de venta. Consulte al administrador."
                    : "Sus permisos cambiaron en Odoo. Vuelva a iniciar sesión.";
                await Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Sesión finalizada", detail: detail)
                    .ExecuteAsync(context);
                return;
            }
        }

        await next(context);
    }
}
