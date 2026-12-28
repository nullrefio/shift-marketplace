namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// Stand-in for Credential Vault (decision D5): this project never owns credential truth. Same shape as the fields the eligibility gate needs, so the provider can be swapped and this table dropped (step 18).
/// </summary>
public class ClinicianCredentialSnapshot : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int State = 2;
        public const int SourceNote = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public Guid ClinicianId { get; set; }

    [Required, EnumConstraint(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; set; }

    /// <summary>Set for a certification (BLS, ACLS...).</summary>
    // Nullable on purpose, so no [EnumConstraint]: it rejects null (same finding as Timesheets InvoiceLine.RateType). Services only assign a real value or null.
    public CertificationConstants? Certification { get; set; }

    /// <summary>Set for a license: the discipline it licenses.</summary>
    // Nullable on purpose, so no [EnumConstraint]: it rejects null (same finding as Timesheets InvoiceLine.RateType). Services only assign a real value or null.
    public DisciplineConstants? Discipline { get; set; }

    /// <summary>Two-letter issuing state, for a license.</summary>
    [MaxLength(MaxLengthValues.State)]
    public string? State { get; set; }

    /// <summary>Eligibility compares this to the shift's date, never to today.</summary>
    public DateOnly? ExpiresOn { get; set; }

    [Required, EnumConstraint(typeof(CredentialStatusConstants))]
    public CredentialStatusConstants Status { get; set; }

    [MaxLength(MaxLengthValues.SourceNote)]
    public string? SourceNote { get; set; }

    /// <summary>The smallest expiry reminder already sent for this expiry date (30, 14 or 7); null when none has been. Cleared when the expiry date changes.</summary>
    public int? LastReminderDays { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
}
