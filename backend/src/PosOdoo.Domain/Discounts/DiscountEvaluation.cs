namespace PosOdoo.Domain.Discounts;

/// <summary>
/// Resultado de evaluar una política: si se permite y qué porcentaje recibe cada producto.
/// </summary>
public record DiscountEvaluation(
    bool IsAllowed,
    IReadOnlyDictionary<int, decimal> LinePercents,
    string? RejectionReason = null)
{
    public static DiscountEvaluation None() =>
        new(true, new Dictionary<int, decimal>());

    public static DiscountEvaluation Rejected(string reason) =>
        new(false, new Dictionary<int, decimal>(), reason);

    public static DiscountEvaluation Allowed(IReadOnlyDictionary<int, decimal> linePercents) =>
        new(true, linePercents);
}
