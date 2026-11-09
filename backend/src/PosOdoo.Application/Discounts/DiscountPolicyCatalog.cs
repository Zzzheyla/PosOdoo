using Microsoft.Extensions.Options;

namespace PosOdoo.Application.Discounts;

public class DiscountOptions
{
    public const string SectionKey = "Discounts";

    /// <summary>Códigos de las políticas habilitadas (RF-06). Si está vacío, solo "NINGUNO".</summary>
    public List<string> EnabledCodes { get; set; } = [];
}

/// <summary>
/// Reúne las estrategias registradas en DI y expone solo las habilitadas por configuración.
/// El caso de uso pide una política por código y no conoce las clases concretas.
/// </summary>
public class DiscountPolicyCatalog(IEnumerable<IDiscountPolicy> policies, IOptions<DiscountOptions> options)
{
    readonly IReadOnlyList<IDiscountPolicy> EnabledField = policies
        .Where(p => p.Code == NoDiscountPolicy.PolicyCode ||
                    options.Value.EnabledCodes.Contains(p.Code, StringComparer.OrdinalIgnoreCase))
        .ToList();

    public IReadOnlyList<IDiscountPolicy> Enabled => EnabledField;

    public IDiscountPolicy? Find(string? code)
    {
        string wanted = string.IsNullOrWhiteSpace(code) ? NoDiscountPolicy.PolicyCode : code.Trim();
        return EnabledField.FirstOrDefault(p => string.Equals(p.Code, wanted, StringComparison.OrdinalIgnoreCase));
    }
}
