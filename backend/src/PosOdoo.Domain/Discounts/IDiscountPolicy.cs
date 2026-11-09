using PosOdoo.Domain.Sales;

namespace PosOdoo.Domain.Discounts;

/// <summary>
/// Patrón Strategy (GoF): cada política de descuento es una estrategia intercambiable.
/// Agregar una política nueva = crear una clase y registrarla; no se toca el caso de uso (RF-07, P10).
/// </summary>
public interface IDiscountPolicy
{
    /// <summary>Código que envía el cliente para elegir la política.</summary>
    string Code { get; }

    /// <summary>Descripción legible para el operador.</summary>
    string Description { get; }

    DiscountEvaluation Evaluate(SaleAggregate sale);
}
