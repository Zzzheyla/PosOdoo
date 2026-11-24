using System.Globalization;
using Microsoft.Extensions.Options;
using PosOdoo.Application.Documents;
using PosOdoo.Application.Gateways;

namespace PosOdoo.Infrastructure.Pdf;

/// <summary>
/// Adaptador del puerto ISalePdfGenerator: arma el comprobante en A4 con los datos de Odoo.
/// Textos a la izquierda y números a la derecha, para sumar a la vista.
/// </summary>
internal class SalePdfGenerator(IOptions<DocumentOptions> options) : ISalePdfGenerator
{
    const float Margin = 40f;
    const float Right = PdfDocumentBuilder.PageWidth - Margin;
    const float RowHeight = 17f;
    const float BottomLimit = PdfDocumentBuilder.PageHeight - 90f;

    // Columnas de la tabla: el producto a la izquierda; el resto son números, alineados a su borde derecho.
    const float ProductX = Margin + 6;
    const float ProductWidth = 205f;
    const float QuantityRight = 292f;
    const float UnitPriceRight = 362f;
    const float DiscountRight = 410f;
    const float SubtotalRight = 482f;
    const float TotalRight = Right - 6;

    static readonly NumberFormatInfo Numbers = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = "." };

    static readonly Dictionary<string, string> States = new()
    {
        ["draft"] = "Pendiente", ["paid"] = "Pagada", ["done"] = "Contabilizada",
        ["invoiced"] = "Facturada", ["cancel"] = "Cancelada"
    };

    public byte[] Generate(ErpSaleDetail sale)
    {
        var o = options.Value;
        var h = sale.Header;
        var pdf = new PdfDocumentBuilder();
        string date = h.DateUtc.AddHours(o.UtcOffsetHours).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

        // Encabezado
        pdf.FillRect(0, 0, PdfDocumentBuilder.PageWidth, 6, 0.05f, 0.43f, 0.99f);
        pdf.Text(Margin, 34, o.CompanyName, 18, bold: true);
        pdf.Text(Margin, 58, "Punto de venta integrado con Odoo", 9, gray: 0.4f);
        pdf.Text(Right, 32, o.Title, 14, bold: true, align: TextAlign.Right);
        pdf.Text(Right, 52, $"N.º {h.Name}", 10, align: TextAlign.Right);
        pdf.Text(Right, 66, $"Fecha: {date}", 10, align: TextAlign.Right);
        pdf.Line(Margin, 88, Right, 88);

        // Datos de la venta
        bool finalConsumer = string.IsNullOrWhiteSpace(sale.CustomerIdentification) || sale.CustomerIdentification == "9999999999999";
        float top = 100;
        Field(pdf, Margin, top, "Cliente", h.CustomerName);
        Field(pdf, 320, top, "Cajero", h.CashierName);
        top += 16;
        Field(pdf, Margin, top, "Identificación", finalConsumer ? "Consumidor final" : sale.CustomerIdentification!);
        Field(pdf, 320, top, "Estado", States.GetValueOrDefault(h.State, h.State));
        top += 16;
        Field(pdf, Margin, top, "Referencia", h.Reference);
        Field(pdf, 320, top, "Sesión", h.SessionName ?? "");
        top += 30;

        // Detalle
        top = TableHeader(pdf, top);
        int row = 0;
        foreach (var line in sale.Lines)
        {
            if (top + RowHeight > BottomLimit)
            {
                pdf.NewPage();
                top = TableHeader(pdf, 50);
            }
            if (row++ % 2 == 1) pdf.FillRect(Margin, top, Right - Margin, RowHeight, 0.96f, 0.97f, 0.98f);
            float text = top + 4;
            pdf.Text(ProductX, text, PdfDocumentBuilder.Fit(line.ProductName, ProductWidth, 9), 9);
            pdf.Text(QuantityRight, text, Quantity(line.Quantity), 9, align: TextAlign.Right);
            pdf.Text(UnitPriceRight, text, Money(line.UnitPrice), 9, align: TextAlign.Right);
            pdf.Text(DiscountRight, text, line.DiscountPercent == 0 ? "—" : $"{line.DiscountPercent.ToString("0.##", Numbers)} %", 9, align: TextAlign.Right);
            pdf.Text(SubtotalRight, text, Money(line.Subtotal), 9, align: TextAlign.Right);
            pdf.Text(TotalRight, text, Money(line.Total), 9, bold: true, align: TextAlign.Right);
            top += RowHeight;
        }
        pdf.Line(Margin, top, Right, top);

        // Totales y pagos (bloque derecho)
        if (top + 150 > BottomLimit)
        {
            pdf.NewPage();
            top = 50;
        }
        top += 12;
        decimal subtotal = h.AmountTotal - h.AmountTax;
        top = Total(pdf, top, "Subtotal", subtotal);
        top = Total(pdf, top, "IVA", h.AmountTax);
        pdf.Line(380, top + 2, Right, top + 2, 0.8f, 0.3f);
        top = Total(pdf, top + 6, "TOTAL", h.AmountTotal, bold: true, size: 12);

        top += 14;
        pdf.Text(380, top, "Pagos", 10, bold: true);
        top += 16;
        foreach (var payment in sale.Payments)
        {
            string label = payment.IsChange ? "Cambio entregado" : payment.PaymentMethod;
            pdf.Text(380, top, PdfDocumentBuilder.Fit(label, 110, 9), 9);
            pdf.Text(Right, top, Money(Math.Abs(payment.Amount)), 9, align: TextAlign.Right);
            top += 14;
        }

        // Pie de página en todas las hojas
        for (int i = 0; i < pdf.PageCount; i++)
        {
            pdf.UsePage(i);
            float footer = PdfDocumentBuilder.PageHeight - 40;
            pdf.Line(Margin, footer - 8, Right, footer - 8);
            pdf.Text(Margin, footer, "Generado por POS Odoo con los datos registrados en Odoo. No reemplaza la factura electrónica del SRI.", 7, gray: 0.45f);
            pdf.Text(Right, footer, $"Página {i + 1} de {pdf.PageCount}", 8, align: TextAlign.Right, gray: 0.3f);
        }

        return pdf.Build($"{o.Title} {h.Name}");
    }

    static void Field(PdfDocumentBuilder pdf, float x, float top, string label, string value)
    {
        pdf.Text(x, top, label + ":", 9, bold: true);
        pdf.Text(x + 78, top, PdfDocumentBuilder.Fit(value, 160, 9), 9);
    }

    static float TableHeader(PdfDocumentBuilder pdf, float top)
    {
        pdf.FillRect(Margin, top, Right - Margin, 20, 0.90f, 0.93f, 0.97f);
        float text = top + 5.5f;
        pdf.Text(ProductX, text, "Producto", 9, bold: true);
        pdf.Text(QuantityRight, text, "Cant.", 9, bold: true, align: TextAlign.Right);
        pdf.Text(UnitPriceRight, text, "P. unitario", 9, bold: true, align: TextAlign.Right);
        pdf.Text(DiscountRight, text, "Desc.", 9, bold: true, align: TextAlign.Right);
        pdf.Text(SubtotalRight, text, "Subtotal", 9, bold: true, align: TextAlign.Right);
        pdf.Text(TotalRight, text, "Total", 9, bold: true, align: TextAlign.Right);
        return top + 22;
    }

    static float Total(PdfDocumentBuilder pdf, float top, string label, decimal amount, bool bold = false, float size = 10)
    {
        pdf.Text(380, top, label, size, bold);
        pdf.Text(Right, top, Money(amount), size, bold, TextAlign.Right);
        return top + size + 7;
    }

    static string Money(decimal value) => (value < 0 ? "-$" : "$") + Math.Abs(value).ToString("#,##0.00", Numbers);

    static string Quantity(decimal value) => value.ToString(value == Math.Truncate(value) ? "#,##0" : "#,##0.##", Numbers);
}
