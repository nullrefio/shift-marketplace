namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// One consent decision about contacting a clinician by text: opting in or out, in the app or by replying a keyword. Rows are only added,
/// so the history shows what the clinician agreed to, when, and which wording they saw. <c>Clinician.SmsOptedIn</c> is the current state.
/// </summary>
public class ContactConsent : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int DisclosureVersion = 40;
        public const int Phone = 40;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "ContactConsentClinicianRecorded", columnIndex: 0)]
    public Guid ClinicianId { get; set; }

    [Required, EnumConstraint(typeof(NotificationChannelConstants))]
    public NotificationChannelConstants Channel { get; set; } = NotificationChannelConstants.Sms;

    /// <summary>True for opting in, false for opting out.</summary>
    [Required]
    public bool Granted { get; set; }

    /// <summary>The version of the disclosure wording in force at the time (see <c>ConsentDisclosure</c>).</summary>
    [Required, MaxLength(MaxLengthValues.DisclosureVersion)]
    public string DisclosureVersion { get; set; } = string.Empty;

    /// <summary>The number the decision covers.</summary>
    [Required, MaxLength(MaxLengthValues.Phone)]
    public string Phone { get; set; } = string.Empty;

    [Required, EnumConstraint(typeof(ConsentSourceConstants))]
    public ConsentSourceConstants Source { get; set; }

    [Required]
    [Indexed(name: "ContactConsentClinicianRecorded", columnIndex: 1)]
    public DateTime RecordedTimestamp { get; set; }

    // Navigation properties
    public virtual Clinician? Clinician { get; set; }
}
