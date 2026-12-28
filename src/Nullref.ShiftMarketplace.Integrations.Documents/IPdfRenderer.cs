namespace Nullref.ShiftMarketplace.Integrations.Documents;

/// <summary>A titled block of lines. Lines wrap; an empty line is a gap.</summary>
public sealed record PdfSection(string Heading, IReadOnlyList<string> Lines);

/// <summary>What goes on the pages, in order: a title, a line under it, then the sections.</summary>
public sealed record PdfDocument(string Title, string Subtitle, IReadOnlyList<PdfSection> Sections);

/// <summary>
/// Turns a report into a PDF file. The production implementation prints the report page with headless
/// Chromium so the PDF matches the page; until that is wired the simulated renderer lays the same figures out as plain text pages.
/// <b>Never throws on content</b>; characters the page cannot show are replaced.
/// </summary>
public interface IPdfRenderer
{
    Task<byte[]> Render(PdfDocument document);
}
