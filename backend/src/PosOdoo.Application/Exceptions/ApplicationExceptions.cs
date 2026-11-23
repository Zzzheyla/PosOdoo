namespace PosOdoo.Application.Exceptions;

/// <summary>Datos de entrada inválidos o reglas de negocio incumplidas (HTTP 400).</summary>
public class ValidationException(IEnumerable<ValidationError> errors)
    : Exception("Los datos enviados no son válidos.")
{
    public IReadOnlyList<ValidationError> Errors { get; } = errors.ToList();

    public ValidationException(string propertyName, string message)
        : this([new ValidationError(propertyName, message)]) { }
}

/// <summary>No hay una sesión POS abierta en Odoo (HTTP 409).</summary>
public class PosSessionUnavailableException(string message) : Exception(message);

/// <summary>La misma clave de idempotencia llegó con datos distintos (HTTP 409).</summary>
public class IdempotencyConflictException(string key)
    : Exception($"La clave de idempotencia {key} ya se usó con otra venta distinta.")
{
    public string Key => key;
}

/// <summary>El recurso pedido no existe (HTTP 404).</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>
/// La venta se envió a Odoo pero no hubo confirmación (timeout o caída a mitad de la operación).
/// NO se informa éxito (RN-07, RF-17). El cliente debe reintentar con la MISMA clave (HTTP 503).
/// </summary>
public class SaleResultUncertainException(string key)
    : Exception("No se pudo confirmar si la venta quedó registrada en Odoo. " +
                "Reintente con la misma operación; el sistema no creará una venta duplicada.")
{
    public string Key => key;
}

/// <summary>Odoo respondió, pero el resultado no cumple lo esperado (estado o total) (HTTP 502).</summary>
public class SaleNotConfirmedException(string message, int? erpOrderId = null) : Exception(message)
{
    public int? ErpOrderId => erpOrderId;
}

/// <summary>Usuario o contraseña incorrectos (HTTP 401).</summary>
public class AuthenticationFailedException(string message) : Exception(message);

/// <summary>El usuario está identificado pero no tiene permiso para esta operación (HTTP 403).</summary>
public class ForbiddenException(string message) : Exception(message);
