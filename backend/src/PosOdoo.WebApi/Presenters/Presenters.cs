using PosOdoo.Application.Security;
using PosOdoo.Application.UseCases.FindCustomer;
using PosOdoo.Application.UseCases.GetActiveSession;
using PosOdoo.Application.UseCases.GetCashiers;
using PosOdoo.Application.UseCases.GetDiscountPolicies;
using PosOdoo.Application.UseCases.GetProductCategories;
using PosOdoo.Application.UseCases.GetProductStock;
using PosOdoo.Application.UseCases.GetSalePdf;
using PosOdoo.Application.UseCases.GetSaleDetail;
using PosOdoo.Application.UseCases.Login;
using PosOdoo.Application.UseCases.RegisterSale;
using PosOdoo.Application.UseCases.SearchProducts;
using PosOdoo.Application.UseCases.SearchSales;
using PosOdoo.Domain.Common;
using PosOdoo.Domain.Customers;
using PosOdoo.WebApi.Security;

namespace PosOdoo.WebApi.Presenters;

internal class SearchProductsPresenter : ISearchProductsOutputPort
{
    public IReadOnlyList<ProductDto> Products { get; private set; } = [];

    public Task Handle(IEnumerable<CatalogProduct> products)
    {
        Products = products.Select(p => new ProductDto(
            p.Id, p.Name, p.Code, p.Barcode, p.UnitPrice, p.TaxRatePercent,
            Money.Round(p.UnitPrice * (1 + p.TaxRatePercent / 100m)),
            p.QuantityAvailable, p.TracksStock)).ToList();
        return Task.CompletedTask;
    }
}

internal class GetProductStockPresenter : IGetProductStockOutputPort
{
    public IReadOnlyList<ProductStockDto> Stock { get; private set; } = [];

    public Task Handle(IEnumerable<ProductStock> stock)
    {
        Stock = stock.Select(s => new ProductStockDto(s.Id, s.TracksStock, s.TracksStock ? s.QuantityAvailable : null)).ToList();
        return Task.CompletedTask;
    }
}

internal class GetProductCategoriesPresenter : IGetProductCategoriesOutputPort
{
    public IReadOnlyList<ProductCategoryDto> Categories { get; private set; } = [];

    public Task Handle(IEnumerable<PosCategoryInfo> categories)
    {
        Categories = categories.Select(c => new ProductCategoryDto(c.Id, c.Name)).ToList();
        return Task.CompletedTask;
    }
}

internal class GetActiveSessionPresenter : IGetActiveSessionOutputPort
{
    public PosSessionDto? Session { get; private set; }

    public Task Handle(PosSessionInfo session)
    {
        Session = new PosSessionDto(session.Id, session.Name, session.State, session.ConfigId, session.ConfigName,
            session.PaymentMethods.Where(m => m.IsSupported)
                .Select(m => new PaymentMethodDto(m.Id, m.Name, m.Type)).ToList());
        return Task.CompletedTask;
    }
}

internal class GetDiscountPoliciesPresenter : IGetDiscountPoliciesOutputPort
{
    public IReadOnlyList<DiscountPolicyDto> Policies { get; private set; } = [];

    public Task Handle(IEnumerable<IDiscountPolicy> policies)
    {
        Policies = policies.Select(p => new DiscountPolicyDto(p.Code, p.Description)).ToList();
        return Task.CompletedTask;
    }
}

internal class RegisterSalePresenter : IRegisterSaleOutputPort
{
    public RegisterSaleResultDto? Result { get; private set; }

    public Task Handle(RegisterSaleResultDto result)
    {
        Result = result;
        return Task.CompletedTask;
    }
}

internal class SearchSalesPresenter : ISearchSalesOutputPort
{
    public PagedResultDto<SaleSummaryDto>? Result { get; private set; }

    public Task Handle(IReadOnlyList<ErpSaleRecord> sales, int page, int pageSize, int totalCount, bool totalIsCapped = false)
    {
        Result = new PagedResultDto<SaleSummaryDto>(sales.Select(ToSummary).ToList(), page, pageSize, totalCount, totalIsCapped);
        return Task.CompletedTask;
    }

    internal static SaleSummaryDto ToSummary(ErpSaleRecord s) =>
        new(s.Id, s.Name, s.Reference, s.DateUtc, s.State, s.AmountTax, s.AmountTotal, s.AmountPaid, s.AmountReturn,
            s.SessionName, s.CashierName, s.CustomerName, s.RegisterName);
}

internal class GetSaleDetailPresenter : IGetSaleDetailOutputPort
{
    public SaleDetailDto? Detail { get; private set; }

    public Task Handle(ErpSaleDetail detail)
    {
        Detail = new SaleDetailDto(
            SearchSalesPresenter.ToSummary(detail.Header),
            detail.CustomerIdentification,
            detail.Lines.Select(l => new SaleDetailLineDto(l.ProductId, l.ProductName, l.Quantity,
                l.UnitPrice, l.DiscountPercent, l.Subtotal, l.Total)).ToList(),
            detail.Payments.Select(p => new SalePaymentDto(p.PaymentMethod, p.Amount, p.IsChange)).ToList());
        return Task.CompletedTask;
    }
}

internal class GetSalePdfPresenter : IGetSalePdfOutputPort
{
    public SalePdfDto? Pdf { get; private set; }

    public Task Handle(ErpSaleDetail sale, byte[] content)
    {
        // Nombre de archivo seguro: "venta-Shop-000012.pdf"
        string name = new(sale.Header.Name.Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());
        Pdf = new SalePdfDto($"venta-{name.Trim('-')}.pdf", content);
        return Task.CompletedTask;
    }
}

/// <summary>Presenta el inicio de sesión como un JWT (detalle de la capa web, no de Application).</summary>
public class LoginPresenter(JwtTokenFactory tokenFactory) : ILoginOutputPort
{
    public TokenDto? Token { get; private set; }

    public Task Handle(DirectoryUser user, PosRole role)
    {
        Token = tokenFactory.Create(user, role);
        return Task.CompletedTask;
    }
}

internal class GetCashiersPresenter : IGetCashiersOutputPort
{
    public IReadOnlyList<CashierDto> Cashiers { get; private set; } = [];

    public Task Handle(IEnumerable<DirectoryUser> users)
    {
        Cashiers = users.Select(u => new CashierDto(u.UserId, u.Name, (u.Role ?? PosRole.Cashier).ToName())).ToList();
        return Task.CompletedTask;
    }
}

internal class FindCustomerPresenter : IFindCustomerOutputPort
{
    public CustomerDto? Customer { get; private set; }

    public Task Handle(ErpCustomer customer, CustomerIdentification identification)
    {
        Customer = new CustomerDto(customer.PartnerId, customer.Name, identification.Number,
            identification.Type.ToString(), customer.Email);
        return Task.CompletedTask;
    }
}

internal static class PresentersDependencyContainer
{
    public static IServiceCollection AddPresenters(this IServiceCollection services)
    {
        services.AddScoped<SearchProductsPresenter>();
        services.AddScoped<ISearchProductsOutputPort>(sp => sp.GetRequiredService<SearchProductsPresenter>());
        services.AddScoped<GetProductStockPresenter>();
        services.AddScoped<IGetProductStockOutputPort>(sp => sp.GetRequiredService<GetProductStockPresenter>());
        services.AddScoped<GetProductCategoriesPresenter>();
        services.AddScoped<IGetProductCategoriesOutputPort>(sp => sp.GetRequiredService<GetProductCategoriesPresenter>());
        services.AddScoped<GetActiveSessionPresenter>();
        services.AddScoped<IGetActiveSessionOutputPort>(sp => sp.GetRequiredService<GetActiveSessionPresenter>());
        services.AddScoped<GetDiscountPoliciesPresenter>();
        services.AddScoped<IGetDiscountPoliciesOutputPort>(sp => sp.GetRequiredService<GetDiscountPoliciesPresenter>());
        services.AddScoped<RegisterSalePresenter>();
        services.AddScoped<IRegisterSaleOutputPort>(sp => sp.GetRequiredService<RegisterSalePresenter>());
        services.AddScoped<SearchSalesPresenter>();
        services.AddScoped<ISearchSalesOutputPort>(sp => sp.GetRequiredService<SearchSalesPresenter>());
        services.AddScoped<GetSalePdfPresenter>();
        services.AddScoped<IGetSalePdfOutputPort>(sp => sp.GetRequiredService<GetSalePdfPresenter>());
        services.AddScoped<GetSaleDetailPresenter>();
        services.AddScoped<IGetSaleDetailOutputPort>(sp => sp.GetRequiredService<GetSaleDetailPresenter>());
        services.AddScoped<LoginPresenter>();
        services.AddScoped<ILoginOutputPort>(sp => sp.GetRequiredService<LoginPresenter>());
        services.AddScoped<GetCashiersPresenter>();
        services.AddScoped<IGetCashiersOutputPort>(sp => sp.GetRequiredService<GetCashiersPresenter>());
        services.AddScoped<FindCustomerPresenter>();
        services.AddScoped<IFindCustomerOutputPort>(sp => sp.GetRequiredService<FindCustomerPresenter>());
        return services;
    }
}
