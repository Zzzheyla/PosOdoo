using PosOdoo.Domain.Sales;

namespace PosOdoo.Domain.Discounts;

/// <summary>
/// 10 % en todas las líneas cuando el importe bruto (sin IVA) es de al menos $50.
/// </summary>
public class MinimumAmountDiscountPolicy : IDiscountPolicy
{
    public const string PolicyCode = "TOTAL10";
    const decimal MinimumAmount = 50m;
    const decimal Percent = 10m;

    public string Code => PolicyCode;
    public string Description => $"{Percent} % en compras desde ${MinimumAmount} (sin IVA)";

    public DiscountEvaluation Evaluate(SaleAggregate sale)
    {
        if (sale.GrossAmount < MinimumAmount)
            return DiscountEvaluation.Rejected(
                $"El descuento {Code} requiere una compra mínima de ${MinimumAmount:N2} sin IVA; " +
                $"la venta suma ${sale.GrossAmount:N2}.");

        return DiscountEvaluation.Allowed(
            sale.Lines.ToDictionary(l => l.ProductId, _ => Percent));
    }
}
