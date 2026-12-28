namespace Nullref.ShiftMarketplace.Integrations.Notifications.Templates;

/// <summary>The wording of one message before the placeholders are filled. <see cref="Html"/> is null for texts and pushes.</summary>
public sealed record TemplateText(string? Subject, string Text, string? Html);

/// <summary>
/// The built-in wording per kind × channel. An admin's <c>message_template</c> row replaces one of these; with no row, these are used.
/// Texts are short enough for one message once the short link is in (the renderer trims the rest if a facility name runs long).
/// </summary>
public static class BuiltInTemplates
{
    private const string EmailText = "Hi {{firstName}},\n\n{{body}}\n{{linkLine}}\n\nShift Marketplace";

    private const string EmailHtml =
        "<div style=\"font-family:Arial,Helvetica,sans-serif;font-size:15px;color:#1f2933;max-width:560px;margin:0 auto\">" +
        "<h2 style=\"font-size:18px;margin:0 0 12px\">{{subject}}</h2>" +
        "<p style=\"margin:0 0 12px\">Hi {{firstName}},</p>" +
        "<p style=\"margin:0 0 16px\">{{body}}</p>" +
        "<p style=\"margin:0 0 16px\"><a href=\"{{link}}\" style=\"color:#0b6bcb\">{{link}}</a></p>" +
        "<p style=\"margin:24px 0 0;color:#667085;font-size:13px\">Shift Marketplace</p></div>";

    public static TemplateText Get(NotificationKindConstants kind, NotificationChannelConstants channel) => channel switch
    {
        NotificationChannelConstants.Email => new TemplateText("{{subject}}", EmailText, EmailHtml),
        NotificationChannelConstants.Sms => new TemplateText(null, Sms(kind), null),
        NotificationChannelConstants.Push => new TemplateText("{{subject}}", Push(kind), null),
        _ => new TemplateText("{{subject}}", "{{body}}", null),
    };

    private static string Sms(NotificationKindConstants kind) => kind switch
    {
        NotificationKindConstants.ShiftOffered => "{{facility}}: {{discipline}} shift {{whenShort}}{{incentiveText}}. {{link}} {{reply}}",
        NotificationKindConstants.ClaimConfirmed or NotificationKindConstants.RequestAccepted => "Booked at {{facility}}, {{whenShort}}. {{arrival}}Details: {{link}}",
        NotificationKindConstants.RequestDeclined => "Your request for {{facility}} {{whenShort}} was not accepted. More shifts: {{link}}",
        NotificationKindConstants.ShiftCancelled => "Cancelled: {{facility}}, {{whenShort}}. {{link}}",
        NotificationKindConstants.ShiftReminder => "Reminder: {{facility}}, {{unit}}, {{whenShort}}. {{arrival}}{{link}}",
        NotificationKindConstants.ShiftReopened => "Open again: {{facility}} {{discipline}} {{whenShort}}. {{link}}",
        NotificationKindConstants.EligibilityLost => "Action needed: you no longer qualify for {{facility}} {{whenShort}}. {{link}}",
        _ => "{{subject}} {{link}}",
    };

    private static string Push(NotificationKindConstants kind) => kind switch
    {
        NotificationKindConstants.ShiftOffered => "{{facility}}, {{unit}}: {{whenShort}}{{incentiveText}}",
        _ => "{{body}}",
    };
}
