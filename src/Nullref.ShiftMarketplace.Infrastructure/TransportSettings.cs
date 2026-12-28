namespace Nullref.ShiftMarketplace.Infrastructure;

/// <summary>
/// Bound from the <c>Transports</c> section: which implementation carries each channel. Only <c>Simulated</c> exists in phase 5
/// (decision S1); any other value reports "not configured" in the notification log instead of pretending to send.
/// </summary>
public class TransportSettings
{
    public const string SectionName = "Transports";
    public const string Simulated = "Simulated";

    public string Email { get; set; } = Simulated;

    public string Sms { get; set; } = Simulated;

    public string Push { get; set; } = Simulated;
}
