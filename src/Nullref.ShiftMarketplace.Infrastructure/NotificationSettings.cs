namespace Nullref.ShiftMarketplace.Infrastructure;

/// <summary>
/// Bound from the <c>Notifications</c> configuration section (decision D10). Both kill switches are
/// off by default in the code; the seed and a deployment turn email, text and push on (with the simulated transports), so the
/// product behaves as live.
/// </summary>
public class NotificationSettings
{
    public const string SectionName = "Notifications";

    /// <summary>Send push notifications. Off by default.</summary>
    public bool PushEnabled { get; set; }

    /// <summary>Send email notifications. Off by default.</summary>
    public bool EmailEnabled { get; set; }

    /// <summary>Send text messages. Off by default.</summary>
    public bool SmsEnabled { get; set; }

    /// <summary>Texts are held from this local hour (the recipient's own zone) until <see cref="QuietHoursEndHour"/>.</summary>
    public int QuietHoursStartHour { get; set; } = 21;

    public int QuietHoursEndHour { get; set; } = 8;

    /// <summary>Seconds between a message being sent and its delivery receipt, in the simulated transports.</summary>
    public int DeliveryLagSeconds { get; set; } = 5;

    /// <summary>The address in links inside messages, without a trailing slash.</summary>
    public string PublicBaseUrl { get; set; } = "http://localhost:5734";

    /// <summary>No clinician is sent more than this many shift offers in one calendar day (the throttle).</summary>
    public int MaxOffersPerClinicianPerDay { get; set; } = 5;
}
