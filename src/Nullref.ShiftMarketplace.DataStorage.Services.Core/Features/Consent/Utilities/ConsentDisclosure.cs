namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Utilities;

/// <summary>
/// The wording a clinician agrees to when they turn text messages on, and its version. A consent row records the version, so a change
/// to the wording here (with a new version) shows up as a different agreement in the history. Never edit a published text in place.
/// </summary>
public static class ConsentDisclosure
{
    public const string Version = "sms-2026-10";

    public const string Text =
        "I agree to receive text messages from Shift Marketplace at this number about shifts that match me, my bookings and changes to them. " +
        "Message frequency varies. Message and data rates may apply. Agreeing is not a condition of working shifts. " +
        "Reply STOP at any time to opt out, or HELP for help.";
}

/// <summary>Phone numbers as people type them, kept in one shape for comparing and sending.</summary>
public static class PhoneNumbers
{
    /// <summary>"+12125550124" for a US number written any usual way, "+" and digits for an international one; null when it is neither.</summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        var digits = new string(trimmed.Where(char.IsAsciiDigit).ToArray());
        if (trimmed.StartsWith('+'))
            return digits.Length is >= 8 and <= 15 ? "+" + digits : null;
        if (digits.Length == 10) return "+1" + digits;
        if (digits.Length == 11 && digits[0] == '1') return "+" + digits;
        return null;
    }

    /// <summary>The last ten digits, which is what two spellings of one US number share.</summary>
    public static string Tail(string? value)
    {
        var digits = new string((value ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        return digits.Length <= 10 ? digits : digits[^10..];
    }

    public static bool Same(string? a, string? b) => Tail(a).Length >= 7 && Tail(a) == Tail(b);
}
