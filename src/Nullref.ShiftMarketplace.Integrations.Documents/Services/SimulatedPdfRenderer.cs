using System.Text;

namespace Nullref.ShiftMarketplace.Integrations.Documents.Services;

/// <summary>
/// The stand-in renderer. TODO(phase5-stub:PDF-RENDER): replace with headless Chromium printing the report page (move <c>[ScopedLifetime]</c>).
/// It writes a valid single-font PDF 1.4 by hand: A4, Helvetica, wrapped lines, one heading style, page numbers. No layout beyond that.
/// </summary>
[ScopedLifetime]
public sealed class SimulatedPdfRenderer : IPdfRenderer
{
    private const double Width = 595, Height = 842, Margin = 56, Body = 10, Heading = 13, TitleSize = 20;
    private const int WrapColumns = 92;

    public Task<byte[]> Render(PdfDocument document)
    {
        var pages = Layout(document);
        return Task.FromResult(Write(pages));
    }

    private sealed record Line(string Text, double Size, bool Bold, double Before);

    private static List<List<Line>> Layout(PdfDocument document)
    {
        var lines = new List<Line> { new(document.Title, TitleSize, true, 0), new(document.Subtitle, Body, false, 4) };
        foreach (var section in document.Sections)
        {
            lines.Add(new Line(section.Heading, Heading, true, 16));
            foreach (var raw in section.Lines)
                foreach (var wrapped in Wrap(raw))
                    lines.Add(new Line(wrapped, Body, false, 3));
        }

        var pages = new List<List<Line>> { new() };
        var y = Height - Margin;
        foreach (var line in lines)
        {
            var need = line.Before + line.Size * 1.2;
            if (y - need < Margin && pages[^1].Count > 0)
            {
                pages.Add([]);
                y = Height - Margin;
            }
            pages[^1].Add(line);
            y -= need;
        }
        return pages;
    }

    private static IEnumerable<string> Wrap(string text)
    {
        text = Clean(text);
        if (text.Length == 0) { yield return string.Empty; yield break; }
        while (text.Length > WrapColumns)
        {
            var cut = text.LastIndexOf(' ', WrapColumns);
            if (cut <= 0) cut = WrapColumns;
            yield return text[..cut].TrimEnd();
            text = text[cut..].TrimStart();
        }
        yield return text;
    }

    /// <summary>Latin-1 only (the standard fonts); anything else becomes "?".</summary>
    private static string Clean(string text)
        => new(text.Select(c => c is '\t' ? ' ' : c < 32 || c > 255 ? '?' : c).ToArray());

    private static string Escape(string text) => text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

    private static byte[] Write(List<List<Line>> pages)
    {
        var latin1 = Encoding.Latin1;
        var objects = new List<string>();   // object n is objects[n - 1]
        // 1 catalog, 2 pages, 3 regular font, 4 bold font, then (page, content) pairs.
        var kids = string.Join(" ", pages.Select((_, i) => $"{5 + i * 2} 0 R"));
        objects.Add("<< /Type /Catalog /Pages 2 0 R >>");
        objects.Add($"<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>");
        objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");

        for (var p = 0; p < pages.Count; p++)
        {
            var content = new StringBuilder();
            var y = Height - Margin;
            foreach (var line in pages[p])
            {
                y -= line.Before + line.Size * 1.2;
                if (line.Text.Length > 0)
                    content.Append($"BT /{(line.Bold ? "F2" : "F1")} {line.Size:0.#} Tf {Margin:0.#} {y:0.##} Td ({Escape(line.Text)}) Tj ET\n");
            }
            content.Append($"BT /F1 8 Tf {Width / 2 - 20:0.#} 30 Td (Page {p + 1} of {pages.Count}) Tj ET\n");

            var stream = content.ToString();
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {Width} {Height}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {6 + p * 2} 0 R >>");
            objects.Add($"<< /Length {latin1.GetByteCount(stream)} >>\nstream\n{stream}endstream");
        }

        using var output = new MemoryStream();
        void Put(string text) { var b = latin1.GetBytes(text); output.Write(b, 0, b.Length); }

        Put("%PDF-1.4\n");
        var offsets = new List<long>();
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(output.Position);
            Put($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        var xref = output.Position;
        Put($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
            Put($"{offset:D10} 00000 n \n");
        Put($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return output.ToArray();
    }
}
