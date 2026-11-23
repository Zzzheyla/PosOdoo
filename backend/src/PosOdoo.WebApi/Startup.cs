using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using PosOdoo.Application.Discounts;
using PosOdoo.Infrastructure.Odoo;
using PosOdoo.Infrastructure.Pdf;
using PosOdoo.WebApi.Controllers;
using PosOdoo.WebApi.ExceptionHandlers;
using PosOdoo.WebApi.Presenters;
using PosOdoo.WebApi.Security;

namespace PosOdoo.WebApi;

internal static class Startup
{
    const string FrontendCorsPolicy = "Frontend";

    public static WebApplication CreateWebApplication(this WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        // Publicado (Production) también lee los secretos guardados con "dotnet user-secrets" en esta computadora.
        if (!builder.Environment.IsDevelopment())
            config.AddUserSecrets(typeof(Startup).Assembly, optional: true);

        builder.Services
            .AddApplicationServices(o => config.GetSection(DiscountOptions.SectionKey).Bind(o))
            .AddInfrastructureServices(o => config.GetSection(OdooOptions.SectionKey).Bind(o))
            .AddPresenters()
            .AddExceptionHandlers()
            .AddSecurityServices(o => config.GetSection(AuthOptions.SectionKey).Bind(o));
        builder.Services.Configure<DocumentOptions>(config.GetSection(DocumentOptions.SectionKey));
        // Errores de formato en la URL o en el cuerpo (por ejemplo, page=abc) también llegan al manejador
        // de excepciones, que responde en español, en Development y en Production.
        builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);

        var auth = config.GetSection(AuthOptions.SectionKey).Get<AuthOptions>() ?? new AuthOptions();
        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = auth.Issuer,
                    ValidateAudience = true,
                    ValidAudience = auth.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = JwtTokenFactory.SigningKey(auth),
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role,
                    NameClaimType = System.Security.Claims.ClaimTypes.Name
                };
            });
        // Roles del POS: Cashier (Punto de venta / Usuario) y Manager (Punto de venta / Administrador).
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(PosClaims.ManagerPolicy, policy => policy.RequireRole(nameof(PosOdoo.Application.Security.PosRole.Manager)));

        builder.Services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy => policy
            .WithOrigins(config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"])
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("Idempotency-Key")));

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "POS Odoo API",
                Version = "v1",
                Description = "API REST del punto de venta (Ecuador) integrada con Odoo 20 Community por JSON-2. " +
                              "Inicie sesión en POST /api/auth/login con una cuenta de Odoo, pulse Authorize y pegue el token."
            });
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Token obtenido en POST /api/auth/login"
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });

        return builder.Build();
    }

    public static WebApplication ConfigureWebApplication(this WebApplication app)
    {
        app.UseExceptionHandler(_ => { });

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        // Versión publicada: el frontend compilado vive en wwwroot y se sirve desde el mismo puerto que la API,
        // así otra PC de la red solo necesita un navegador: http://<IP del servidor>:5080 (sin dominio).
        string? index = app.Environment.WebRootPath is string root ? Path.Combine(root, "index.html") : null;
        bool servesFrontend = index is not null && File.Exists(index);
        if (servesFrontend)
        {
            app.UseDefaultFiles();
            app.UseStaticFiles();
        }

        app.UseCors(FrontendCorsPolicy);
        app.UseAuthentication();
        app.UseMiddleware<AccountStatusMiddleware>();
        app.UseAuthorization();

        app.MapPosEndpoints();

        if (servesFrontend)
        {
            // Rutas de React (/history, /sales/5...) devuelven index.html; las rutas /api inexistentes siguen dando 404.
            app.MapFallback(async context =>
            {
                if (context.Request.Path.StartsWithSegments("/api"))
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }
                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.SendFileAsync(index!);
            });
        }
        return app;
    }
}
