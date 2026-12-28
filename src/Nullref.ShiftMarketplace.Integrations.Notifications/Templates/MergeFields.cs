namespace Nullref.ShiftMarketplace.Integrations.Notifications.Templates;

/// <summary>One placeholder a template may use, written <c>{{name}}</c>.</summary>
public sealed record MergeField(string Name, string Description, string Sample);

/// <summary>The placeholders each kind of message can fill. The editor lists them, and a template that uses any other is refused.</summary>
public static class MergeFields
{
    private static readonly MergeField[] s_common =
    [
        new("name", "The recipient's full name", "Alex Rivera"),
        new("firstName", "The recipient's first name", "Alex"),
        new("subject", "The headline the system wrote for this message", "New RN shift at Riverside Medical Center"),
        new("body", "The detail the system wrote for this message", "Riverside Medical Center, 4 West: Mon Oct 26, 7:00 AM to 7:00 PM (America/Chicago)."),
    ];

    private static readonly MergeField[] s_shift =
    [
        new("facility", "The facility's name", "Riverside Medical Center"),
        new("unit", "The unit", "4 West"),
        new("discipline", "The discipline the shift is for", "RN"),
        new("when", "Day, date and times with the time zone", "Mon Oct 26, 7:00 AM to 7:00 PM (America/Chicago)"),
        new("whenShort", "Day, date and times, short", "Mon Oct 26 7a-7p"),
        new("incentive", "The incentive, or empty", "$25 (Weekend premium)"),
        new("incentiveText", "The incentive as a short suffix, or empty", " (+$25)"),
        new("arrival", "Who to ask for on arrival, with a trailing space, or empty", "Ask for Dana Kim, (312) 555-0100. "),
        new("reply", "What to text back to act on it: Reply YES to book, or Reply YES to request", "Reply YES to book"),
        new("link", "A short link to the shift", "https://shiftmarketplace.cc/s/aB3dE9xK"),
        new("linkLine", "A line that opens the link, or empty", "Open in Shift Marketplace: https://shiftmarketplace.cc/s/aB3dE9xK"),
    ];

    private static readonly NotificationKindConstants[] s_noShift =
    [
        NotificationKindConstants.BusinessReviewReady,
        NotificationKindConstants.EscalationAlert,
        NotificationKindConstants.FloatPoolAdded,
        NotificationKindConstants.PayAdvancePaid,
        NotificationKindConstants.CredentialExpiring,
        NotificationKindConstants.CredentialReviewed,
    ];

    /// <summary>The kinds that have an editable template. Unknown and the direct text reply are not.</summary>
    public static IReadOnlyList<NotificationKindConstants> Kinds { get; } =
        Enum.GetValues<NotificationKindConstants>().Where(x => x is not (NotificationKindConstants.Unknown or NotificationKindConstants.SmsReply)).ToList();

    public static IReadOnlyList<NotificationChannelConstants> Channels { get; } =
        [NotificationChannelConstants.Email, NotificationChannelConstants.Sms, NotificationChannelConstants.Push];

    public static IReadOnlyList<MergeField> For(NotificationKindConstants kind)
        => s_noShift.Contains(kind) ? s_common : [.. s_common, .. s_shift];

    public static IReadOnlyDictionary<string, string> Samples(NotificationKindConstants kind)
        => For(kind).ToDictionary(x => x.Name, x => x.Sample);
}
