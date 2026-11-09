namespace PosOdoo.Domain.Common;

/// <summary>
/// Redondeo monetario único para todo el dominio (2 decimales, mitad hacia arriba),
/// igual al que aplica Odoo con la moneda USD.
/// </summary>
public static class Money
{
    public static decimal Round(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    /// <summary>Tolerancia aceptada al comparar importes calculados por sistemas distintos.</summary>
    public const decimal Tolerance = 0.01m;

    public static bool AreEqual(decimal a, decimal b) => Math.Abs(a - b) <= Tolerance;
}
