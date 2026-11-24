using Microsoft.Extensions.Options;
using PosOdoo.Application.Discounts;
using PosOdoo.Application.Dtos;
using PosOdoo.Application.Security;
using PosOdoo.Application.UseCases.GetActiveSession;
using PosOdoo.Application.UseCases.RegisterSale;
using PosOdoo.Application.Validation;
using PosOdoo.Domain.Discounts;

namespace PosOdoo.UnitTests.Fakes;

public class CapturingRegisterSaleOutputPort : IRegisterSaleOutputPort
{
    public RegisterSaleResultDto? Result { get; private set; }
    public int Calls { get; private set; }
    public Task Handle(RegisterSaleResultDto result) { Result = result; Calls++; return Task.CompletedTask; }
}

/// <summary>Arma el caso de uso RegisterSale con dobles de prueba.</summary>
public class RegisterSaleFixture
{
    public FakePosErpGateway Gateway { get; } = new();
    public FakeIdempotencyStore Store { get; } = new();
    public CapturingRegisterSaleOutputPort Output { get; } = new();
    public List<IDiscountPolicy> Policies { get; } =
        [new NoDiscountPolicy(), new MinimumAmountDiscountPolicy(), new VolumeDiscountPolicy()];
    public List<string> EnabledCodes { get; } = ["TOTAL10", "VOLUMEN5"];
    public ICurrentUser CurrentUser { get; set; } = FakeCurrentUser.Cashier();

    public IRegisterSaleInputPort CreateInteractor() => new RegisterSaleInteractor(
        Gateway, new ActiveSessionFinder(Gateway, CurrentUser), Store,
        new DiscountPolicyCatalog(Policies, Options.Create(new DiscountOptions { EnabledCodes = EnabledCodes })),
        new RegisterSaleValidator(),
        CurrentUser,
        Output);

    public static RegisterSaleDto TwoProductsCash(string? discount = null, decimal? cashReceived = null,
        SaleCustomerDto? customer = null) => new(
        [new RegisterSaleLineDto(3, 1, 10m), new RegisterSaleLineDto(4, 1, 15m)], PaymentMethodId: 1, discount,
        cashReceived, customer);
}
