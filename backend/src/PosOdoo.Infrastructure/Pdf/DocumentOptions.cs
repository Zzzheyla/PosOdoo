namespace PosOdoo.Infrastructure.Pdf;

/// <summary>Datos que aparecen en el PDF de la venta (sección "Documents" de appsettings.json).</summary>
public class DocumentOptions
{
    public const string SectionKey = "Documents";

    public string CompanyName { get; set; } = "POS Odoo";
    public string Title { get; set; } = "COMPROBANTE DE VENTA";
    /// <summary>Ecuador continental: UTC-5 todo el año (no tiene horario de verano).</summary>
    public int UtcOffsetHours { get; set; } = -5;
}
