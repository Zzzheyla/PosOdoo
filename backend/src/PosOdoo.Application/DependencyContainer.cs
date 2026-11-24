using Microsoft.Extensions.DependencyInjection;
using PosOdoo.Application.Discounts;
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

namespace Microsoft.Extensions.DependencyInjection;

public static class ApplicationDependencyContainer
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services, Action<DiscountOptions> configureDiscounts)
    {
        services.Configure(configureDiscounts);

        services.AddScoped<ISearchProductsInputPort, SearchProductsInteractor>();
        services.AddScoped<IGetProductCategoriesInputPort, GetProductCategoriesInteractor>();
        services.AddScoped<IGetProductStockInputPort, GetProductStockInteractor>();
        services.AddScoped<IGetSalePdfInputPort, GetSalePdfInteractor>();
        services.AddScoped<ActiveSessionFinder>();
        services.AddScoped<IGetActiveSessionInputPort, GetActiveSessionInteractor>();
        services.AddScoped<IGetDiscountPoliciesInputPort, GetDiscountPoliciesInteractor>();
        services.AddScoped<IRegisterSaleInputPort, RegisterSaleInteractor>();
        services.AddScoped<ISearchSalesInputPort, SearchSalesInteractor>();
        services.AddScoped<IGetSaleDetailInputPort, GetSaleDetailInteractor>();
        services.AddScoped<ILoginInputPort, LoginInteractor>();
        services.AddScoped<IGetCashiersInputPort, GetCashiersInteractor>();
        services.AddScoped<IFindCustomerInputPort, FindCustomerInteractor>();
        services.AddScoped<PosOdoo.Application.Admin.UserAdminService>();
        services.AddScoped<PosOdoo.Application.Admin.ProductAdminService>();
        services.AddScoped<PosOdoo.Application.Admin.ProfileService>();

        services.AddScoped<AccountStatusChecker>();
        services.AddScoped<PosOdoo.Application.UseCases.PendingSales.ISaleQuoteService, PosOdoo.Application.UseCases.PendingSales.SaleQuoteService>();
        services.AddScoped<PosOdoo.Application.UseCases.InvoiceSale.ISaleInvoiceService, PosOdoo.Application.UseCases.InvoiceSale.SaleInvoiceService>();
        services.AddScoped<PosOdoo.Application.UseCases.PendingSales.IPendingSaleService, PosOdoo.Application.UseCases.PendingSales.PendingSaleService>();
        services.AddSingleton<RegisterSaleValidator>();
        services.AddScoped<DiscountPolicyCatalog>();

        // Estrategias de descuento: para agregar una nueva, crear la clase y registrarla aquí (RF-07).
        services.AddSingleton<IDiscountPolicy, NoDiscountPolicy>();
        services.AddSingleton<IDiscountPolicy, MinimumAmountDiscountPolicy>();
        services.AddSingleton<IDiscountPolicy, VolumeDiscountPolicy>();

        return services;
    }
}
