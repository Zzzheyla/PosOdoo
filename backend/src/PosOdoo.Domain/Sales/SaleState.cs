namespace PosOdoo.Domain.Sales;

/// <summary>
/// Ciclo de vida de una venta dentro de la API.
/// Se modela con un enum y transiciones validadas en el agregado: con cuatro estados
/// y reglas simples, el patrón State añadiría clases sin aportar flexibilidad real.
/// </summary>
public enum SaleState
{
    /// <summary>En preparación: se pueden agregar líneas y aplicar descuentos.</summary>
    Draft,
    /// <summary>Confirmada por el operador: ya no se edita (RN-06).</summary>
    Confirmed,
    /// <summary>Odoo confirmó el registro y el pago (RN-07).</summary>
    Registered,
    /// <summary>Se envió a Odoo pero no hubo confirmación (timeout): resultado incierto.</summary>
    Uncertain
}
