using System.Text;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Utilities;

/// <summary>
/// Minimal RFC 4180 CSV. A cell that starts with <c>= + - @</c> is prefixed with an apostrophe so a spreadsheet never runs it as a formula
/// (a clinician's name or a note is user text). Numbers pass through <see cref="Num"/> so they are never mistaken for text.
/// </summary>
public sealed class CsvWriter
{
    private readonly StringBuilder _text = new();

    public CsvWriter Row(params string?[] cells)
    {
        _text.Append(string.Join(',', cells.Select(Escape))).Append("\r\n");
        return this;
    }

    public static string Num(decimal value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    public static string Escape(string? cell)
    {
        if (string.IsNullOrEmpty(cell)) return string.Empty;
        if (cell[0] is '=' or '+' or '-' or '@' or '\t' or '\r' && !IsPlainNumber(cell)) cell = "'" + cell;
        return cell.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + cell.Replace("\"", "\"\"") + "\"" : cell;
    }

    private static bool IsPlainNumber(string cell) => decimal.TryParse(cell, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _);

    public byte[] ToBytes() => new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(_text.ToString())).ToArray();
}
