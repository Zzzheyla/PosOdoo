using PosOdoo.Application.Discounts;

namespace PosOdoo.Application.UseCases.GetDiscountPolicies;

public interface IGetDiscountPoliciesInputPort
{
    Task Handle();
}

public interface IGetDiscountPoliciesOutputPort
{
    IReadOnlyList<DiscountPolicyDto> Policies { get; }
    Task Handle(IEnumerable<IDiscountPolicy> policies);
}

internal class GetDiscountPoliciesInteractor(DiscountPolicyCatalog catalog, IGetDiscountPoliciesOutputPort outputPort)
    : IGetDiscountPoliciesInputPort
{
    public Task Handle() => outputPort.Handle(catalog.Enabled);
}
