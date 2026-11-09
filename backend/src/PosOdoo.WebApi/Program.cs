using PosOdoo.WebApi;

WebApplication.CreateBuilder(args)
    .CreateWebApplication()
    .ConfigureWebApplication()
    .Run();

// Permite usar WebApplicationFactory en pruebas de integración.
public partial class Program;
