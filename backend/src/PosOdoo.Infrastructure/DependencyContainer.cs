using System.Threading;
using Microsoft.Extensions.Options;
using PosOdoo.Application.Documents;
using PosOdoo.Application.Gateways;
using PosOdoo.Application.Idempotency;
using PosOdoo.Application.Security;
using PosOdoo.Infrastructure.Idempotency;
using PosOdoo.Infrastructure.Odoo;
using PosOdoo.Infrastructure.Pdf;

namespace Microsoft.Extensions.DependencyInjection;

public static class InfrastructureDependencyContainer
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services, Action<OdooOptions> configureOdoo)
    {
        services.Configure(configureOdoo);

        services.AddHttpClient<OdooJson2Client>((sp, http) =>
        {
            var options = sp.GetRequiredService<IOptions<OdooOptions>>().Value;
            http.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            // El tiempo límite se aplica por llamada (OdooJson2Client.Call), para que cerrar una caja pueda tardar más.
            http.Timeout = Timeout.InfiniteTimeSpan;
        });

        // Cliente aparte para el login: sin cookies, para no reutilizar sesiones de Odoo entre usuarios.
        services.AddHttpClient<IUserDirectory, OdooUserDirectory>((sp, http) =>
        {
            var options = sp.GetRequiredService<IOptions<OdooOptions>>().Value;
            http.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { UseCookies = false });

        services.AddScoped<IPosErpGateway, OdooPosGateway>();
        services.AddScoped<PosOdoo.Application.Admin.IAdminGateway, OdooAdminGateway>();
        services.AddScoped<PosOdoo.Application.Admin.IProductAdminGateway, OdooProductAdminGateway>();
        services.AddSingleton<ISalePdfGenerator, SalePdfGenerator>();
        services.AddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();
        return services;
    }
}
