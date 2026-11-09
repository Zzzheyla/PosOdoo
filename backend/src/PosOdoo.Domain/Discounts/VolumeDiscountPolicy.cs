using PosOdoo.Domain.Sales;

namespace PosOdoo.Domain.Discounts;

/// <summary>
/// 5 % solo en las líneas que lleven 5 unidades o más del mismo producto.
/// </summary>
public class VolumeDiscountPolicy : IDiscountPolicy
{
    public const string PolicyCode = "VOLUMEN5";
    const decimal MinimumQuantity = 5m;
    const decimal Percent = 5m;

    public string Code => PolicyCode;
    public string Description => $"{Percent} % en productos con {MinimumQuantity} unidades o más";

    public DiscountEvaluation Evaluate(SaleAggregate sale)
    {
        var eligible = sale.Lines
            .Where(l => l.Quantity >= MinimumQuantity)
            .ToDictionary(l => l.ProductId, _ => Percent);

        return eligible.Count == 0
            ? DiscountEvaluation.Rejected(
                $"El descuento {Code} requiere al menos {MinimumQuantity} unidades de un mismo producto.")
            : DiscountEvaluation.Allowed(eligible);
    }
}
