using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace PosOdoo.WebApi.ExceptionHandlers;

/// <summary>
/// Traduce cada excepción del contrato a un ProblemDetails coherente (RNF-08).
/// Nunca se reenvían trazas internas de Odoo ni de .NET al navegador (RF-17).
/// </summary>
internal class PosExceptionHandler(ILogger<PosExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var details = exception switch
        {
            ValidationException ex => Problem(StatusCodes.Status400BadRequest, "Datos no válidos",
                "Corrija los errores indicados e intente de nuevo.", ("errors", ex.Errors)),

            BadHttpRequestException => Problem(StatusCodes.Status400BadRequest, "Solicitud mal formada",
                "Algún dato enviado no tiene el formato esperado (por ejemplo, letras donde va un número). Revise los valores e intente de nuevo."),

            NotFoundException ex => Problem(StatusCodes.Status404NotFound, "No encontrado", ex.Message),

            AuthenticationFailedException ex => Problem(StatusCodes.Status401Unauthorized, "No autenticado", ex.Message),

            UnauthorizedAccessException => Problem(StatusCodes.Status401Unauthorized, "No autenticado",
                "Su sesión no es válida. Vuelva a iniciar sesión."),

            ForbiddenException ex => Problem(StatusCodes.Status403Forbidden, "Acceso denegado", ex.Message),

            PosSessionUnavailableException ex => Problem(StatusCodes.Status409Conflict, "Sesión POS no disponible", ex.Message),

            IdempotencyConflictException ex => Problem(StatusCodes.Status409Conflict, "Operación duplicada", ex.Message,
                ("idempotencyKey", ex.Key)),

            SaleResultUncertainException ex => Problem(StatusCodes.Status503ServiceUnavailable, "Resultado no confirmado",
                ex.Message, ("idempotencyKey", ex.Key), ("retryable", true)),

            SaleNotConfirmedException ex => Problem(StatusCodes.Status502BadGateway, "Venta no confirmada por Odoo",
                ex.Message, ("erpOrderId", ex.ErpOrderId)),

            ErpUnavailableException => Problem(StatusCodes.Status503ServiceUnavailable, "Odoo no disponible",
                "No fue posible comunicarse con Odoo. La operación no se realizó; intente nuevamente.", ("retryable", true)),

            ErpRejectedException ex => Problem(StatusCodes.Status502BadGateway, "Odoo rechazó la operación", ex.Message),

            _ => null
        };

        if (details is null)
        {
            logger.LogError(exception, "Error no controlado");
            details = Problem(StatusCodes.Status500InternalServerError, "Error interno",
                "El servicio no se encuentra disponible. Intente más tarde.");
        }
        else
        {
            logger.LogWarning("{Title}: {Message}", details.Title, exception.Message);
        }

        context.Response.StatusCode = details.Status!.Value;
        await context.Response.WriteAsJsonAsync(details, options: null, contentType: "application/problem+json", ct);
        return true;
    }

    static ProblemDetails Problem(int status, string title, string detail, params (string Key, object? Value)[] extensions)
    {
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        foreach (var (key, value) in extensions) problem.Extensions[key] = value;
        return problem;
    }
}

internal static class ExceptionHandlersDependencyContainer
{
    public static IServiceCollection AddExceptionHandlers(this IServiceCollection services)
    {
        services.AddExceptionHandler<PosExceptionHandler>();
        services.AddProblemDetails();
        return services;
    }
}
