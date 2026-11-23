using System.Globalization;
using System.Text;

namespace PosOdoo.Infrastructure.Pdf;

internal enum TextAlign { Left, Right, Center }

/// <summary>
/// Escritor mínimo de PDF 1.4 (A4) sin dependencias: texto con Helvetica / Helvetica-Bold, líneas y rectángulos.
/// Las coordenadas se dan desde la esquina superior izquierda, en puntos (1/72 de pulgada).
/// </summary>
internal sealed class PdfDocumentBuilder
{
    public const float PageWidth = 595.28f;
    public const float PageHeight = 841.89f;

    readonly List<StringBuilder> pages = [];
    StringBuilder page = null!;

    public PdfDocumentBuilder() => NewPage();

    public int PageCount => pages.Count;

    public void NewPage()
    {
        page = new StringBuilder();
        pages.Add(page);
    }

    /// <summary>Selecciona la página en la que se dibuja (para pies de página al final).</summary>
    public void UsePage(int index) => page = pages[index];

    public static float Width(string text, float size, bool bold = false)
    {
        var widths = bold ? HelveticaMetrics.Bold : HelveticaMetrics.Regular;
        int total = 0;
        foreach (byte b in Encode(text))
            total += b >= 32 ? widths[b - 32] : 0;
        return total * size / 1000f;
    }

    /// <summary>Recorta el texto con "…" para que quepa en el ancho indicado.</summary>
    public static string Fit(string text, float maxWidth, float size, bool bold = false)
    {
        if (Width(text, size, bold) <= maxWidth) return text;
        string ellipsis = "…";
        int length = text.Length;
        while (length > 0 && Width(text[..length] + ellipsis, size, bold) > maxWidth) length--;
        return text[..length].TrimEnd() + ellipsis;
    }

    public void Text(float x, float top, string text, float size, bool bold = false, TextAlign align = TextAlign.Left,
        float gray = 0f)
    {
        float width = Width(text, size, bold);
        float left = align switch
        {
            TextAlign.Right => x - width,
            TextAlign.Center => x - width / 2,
            _ => x
        };
        float baseline = PageHeight - top - size;
        page.Append(Invariant($"{gray:0.###} g BT /{(bold ? "F2" : "F1")} {size:0.##} Tf {left:0.##} {baseline:0.##} Td ("));
        foreach (byte b in Encode(text))
        {
            if (b is (byte)'(' or (byte)')' or (byte)'\\') page.Append('\\').Append((char)b);
            else if (b < 128) page.Append((char)b);
            else page.Append('\\').Append(Convert.ToString(b, 8).PadLeft(3, '0'));
        }
        page.Append(") Tj ET\n");
    }

    public void Line(float x1, float top1, float x2, float top2, float width = 0.5f, float gray = 0.6f) =>
        page.Append(Invariant($"{gray:0.###} G {width:0.##} w {x1:0.##} {PageHeight - top1:0.##} m {x2:0.##} {PageHeight - top2:0.##} l S\n"));

    public void FillRect(float x, float top, float width, float height, float r, float g, float b) =>
        page.Append(Invariant($"{r:0.###} {g:0.###} {b:0.###} rg {x:0.##} {PageHeight - top - height:0.##} {width:0.##} {height:0.##} re f\n"));

    public byte[] Build(string title)
    {
        var objects = new List<byte[]>();
        int fontRegular = 3, fontBold = 4, firstPage = 5;
        var kids = string.Join(" ", Enumerable.Range(0, pages.Count).Select(i => $"{firstPage + i * 2} 0 R"));
        int info = firstPage + pages.Count * 2;

        objects.Add(Ascii("<< /Type /Catalog /Pages 2 0 R >>"));
        objects.Add(Ascii($"<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>"));
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"));
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"));
        for (int i = 0; i < pages.Count; i++)
        {
            int content = firstPage + i * 2 + 1;
            objects.Add(Ascii(Invariant(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth:0.##} {PageHeight:0.##}] /Resources << /Font << /F1 {fontRegular} 0 R /F2 {fontBold} 0 R >> >> /Contents {content} 0 R >>")));
            byte[] stream = Encoding.ASCII.GetBytes(pages[i].ToString());
            objects.Add([.. Ascii($"<< /Length {stream.Length} >>\nstream\n"), .. stream, .. Ascii("\nendstream")]);
        }
        objects.Add([.. Ascii("<< /Title ("), .. EscapeLiteral(title), .. Ascii(") /Producer (POS Odoo) >>")]);

        using var output = new MemoryStream();
        Write(output, "%PDF-1.4\n%âãÏÓ\n");
        var offsets = new List<long>();
        for (int i = 0; i < objects.Count; i++)
        {
            offsets.Add(output.Position);
            Write(output, $"{i + 1} 0 obj\n");
            output.Write(objects[i]);
            Write(output, "\nendobj\n");
        }
        long xref = output.Position;
        Write(output, $"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (long offset in offsets) Write(output, $"{offset:D10} 00000 n \n");
        Write(output, $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R /Info {info} 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return output.ToArray();
    }

    /// <summary>Texto a Windows-1252 (WinAnsi): cubre tildes, ñ, ¿ y ¡. Lo que no existe se reemplaza por "?".</summary>
    static byte[] Encode(string text)
    {
        var bytes = new byte[text.Length];
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            bytes[i] = c switch
            {
                < (char)128 => (byte)c,
                >= (char)0xA0 and <= (char)0xFF => (byte)c,
                '€' => 0x80, '…' => 0x85, '•' => 0x95, '–' => 0x96, '—' => 0x97,
                '‘' => 0x91, '’' => 0x92, '“' => 0x93, '”' => 0x94,
                _ => (byte)'?'
            };
        }
        return bytes;
    }

    static byte[] EscapeLiteral(string text) =>
        Encode(text).SelectMany(b => b is (byte)'(' or (byte)')' or (byte)'\\' ? new[] { (byte)'\\', b } : new[] { b }).ToArray();

    static byte[] Ascii(string text) => Encoding.Latin1.GetBytes(text);
    static void Write(Stream s, string text) => s.Write(Encoding.Latin1.GetBytes(text));
    static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
