using System.Net;
using System.Text.RegularExpressions;

namespace Nullref.ShiftMarketplace.Integrations.Notifications.Templates;

/// <summary>Fills <c>{{name}}</c> placeholders. Values are HTML-encoded when the result is HTML, so a name can never inject markup.</summary>
public static partial class TemplateRenderer
{
    [GeneratedRegex(@"\{\{\s*([A-Za-z][A-Za-z0-9]*)\s*\}\}")]
    private static partial Regex Placeholder();

    /// <summary>Text with every placeholder replaced; an unknown or missing one becomes empty.</summary>
    public static string Render(string template, IReadOnlyDictionary<string, string> fields, bool html = false)
        => Placeholder().Replace(template, m =>
        {
            var value = fields.TryGetValue(m.Groups[1].Value, out var v) ? v : string.Empty;
            return html ? WebUtility.HtmlEncode(value) : value;
        });

    /// <summary>The placeholders in the template that the kind cannot fill.</summary>
    public static IReadOnlyList<string> Unknown(string template, NotificationKindConstants kind)
    {
        var known = MergeFields.For(kind).Select(x => x.Name).ToHashSet(StringComparer.Ordinal);
        return Placeholder().Matches(template).Select(m => m.Groups[1].Value).Where(x => !known.Contains(x)).Distinct().ToList();
    }

    /// <summary>The longest a text message may be and still go out as one segment.</summary>
    public const int SmsLimit = 160;

    /// <summary>
    /// Shortens a text to fit one message: the words before the link are cut with an ellipsis, and the link and anything after it
    /// (such as "Reply YES to book") are kept.
    /// </summary>
    public static string FitSms(string text, string link)
    {
        text = text.Trim();
        if (text.Length <= SmsLimit) return text;

        var at = link.Length > 0 ? text.LastIndexOf(link, StringComparison.Ordinal) : -1;
        if (at > 0)
        {
            var lead = text[..at].TrimEnd();
            var tail = text[(at + link.Length)..];
            var room = SmsLimit - link.Length - tail.Length - 2;
            if (room > 10 && lead.Length > room)
                return lead[..room].TrimEnd() + "… " + link + tail;
        }

        return text[..(SmsLimit - 1)] + "…";
    }
}
