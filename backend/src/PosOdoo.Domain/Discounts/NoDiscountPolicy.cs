using PosOdoo.Domain.Sales;

namespace PosOdoo.Domain.Discounts;

/// <summary>Política por defecto: sin descuento.</summary>
public class NoDiscountPolicy : IDiscountPolicy
{
    public const string PolicyCode = "NINGUNO";
    public string Code => PolicyCode;
    public string Description => "Sin descuento";
    public DiscountEvaluation Evaluate(SaleAggregate sale) => DiscountEvaluation.None();
}
