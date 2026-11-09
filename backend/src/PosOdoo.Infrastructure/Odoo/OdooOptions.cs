namespace PosOdoo.Infrastructure.Odoo;

/// <summary>
/// Configuración de la conexión con Odoo. La ApiKey NUNCA va en appsettings.json:
/// se guarda con "dotnet user-secrets" o en una variable de entorno (Odoo__ApiKey).
/// </summary>
public class OdooOptions
{
    public const string SectionKey = "Odoo";

    public string BaseUrl { get; set; } = "http://127.0.0.1:8069";
    public string Database { get; set; } = "";
    public string ApiKey { get; set; } = "";
    /// <summary>Id del punto de venta (pos.config) que usa esta API.</summary>
    public int PosConfigId { get; set; } = 1;
    public int TimeoutSeconds { get; set; } = 15;
}
