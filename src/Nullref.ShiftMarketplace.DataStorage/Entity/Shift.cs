namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// One open shift: a facility, a unit, a discipline and a start and end. Start and end are instants (UTC); the shift's TimeZoneId (the facility's zone when it was posted) gives them their local day (decision D7).
/// </summary>
public class Shift : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int TimeZoneId = 60;
        public const int IncentiveNote = 300;
        public const int Notes = 2000;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "ShiftFacilityStart", columnIndex: 0)]
    public Guid FacilityId { get; set; }

    [Required]
    [Indexed]
    public Guid FacilityUnitId { get; set; }

    [Required, EnumConstraint(typeof(DisciplineConstants))]
    [Indexed(name: "ShiftOpenLookup", columnIndex: 1)]
    public DisciplineConstants Discipline { get; set; }

    /// <summary>Start instant, UTC.</summary>
    [Required]
    [Indexed(name: "ShiftFacilityStart", columnIndex: 1)]
    public DateTime StartTimestamp { get; set; }

    /// <summary>End instant, UTC.</summary>
    [Required]
    public DateTime EndTimestamp { get; set; }

    /// <summary>The facility's zone when the shift was posted; a later zone change does not move the shift.</summary>
    [Required, MaxLength(MaxLengthValues.TimeZoneId)]
    public string TimeZoneId { get; set; } = string.Empty;

    [Required, EnumConstraint(typeof(ShiftTypeConstants))]
    public ShiftTypeConstants ShiftType { get; set; }

    [Required]
    public int UnpaidBreakMinutes { get; set; }

    /// <summary>Certifications that must be current on the shift's date (jsonb).</summary>
    [Required]
    public List<CertificationConstants> RequiredCertifications { get; set; } = [];

    /// <summary>Years in this unit type the clinician needs. Zero for none.</summary>
    [Required]
    public int MinimumUnitExperienceYears { get; set; }

    /// <summary>Hourly bill rate, from the rate card unless overridden.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal BillRate { get; set; }

    /// <summary>Hourly pay rate, from the rate card unless overridden.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal PayRate { get; set; }

    /// <summary>A visible add-on for a hard-to-fill shift: a separate line, never a hidden change to the base rate (decision D8).</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal IncentiveAmount { get; set; } = 0m;

    [MaxLength(MaxLengthValues.IncentiveNote)]
    public string? IncentiveNote { get; set; }

    /// <summary>Copied from the facility when the shift was posted.</summary>
    [Required, EnumConstraint(typeof(ClaimModeConstants))]
    public ClaimModeConstants ClaimMode { get; set; } = ClaimModeConstants.Request;

    [Required, EnumConstraint(typeof(ShiftStatusConstants))]
    [Indexed(name: "ShiftOpenLookup", columnIndex: 0)]
    public ShiftStatusConstants Status { get; set; } = ShiftStatusConstants.Draft;

    [MaxLength(MaxLengthValues.Notes)]
    public string? Notes { get; set; }

    public DateTime? PostedTimestamp { get; set; }

    public DateTime? CancelledTimestamp { get; set; }

    /// <summary>When the shift was first booked (the first booking only; a rebook after a cancellation does not move it). Time to fill is this minus <see cref="PostedTimestamp"/>.</summary>
    public DateTime? FilledTimestamp { get; set; }

    /// <summary>How many clinicians the eligibility engine said could take the shift when it was posted; null for shifts posted before it was recorded.</summary>
    public int? EligibleCountAtPost { get; set; }

    /// <summary>How much larger every clinician's travel radius counts for this shift, in percent (escalation widens it; zero otherwise).</summary>
    [Required]
    public int RadiusBoostPercent { get; set; }

    // Nullable on purpose, so no [EnumConstraint]: it rejects null (same finding as Timesheets InvoiceLine.RateType). Services only assign a real value or null.
    public CancellationReasonConstants? CancellationReason { get; set; }

    // Navigation properties
    public virtual Facility Facility { get; set; }
    public virtual FacilityUnit FacilityUnit { get; set; }
    public virtual ICollection<ShiftRequest> ShiftRequestList { get; set; } = [];
    public virtual ICollection<Booking> BookingList { get; set; } = [];
    public virtual ICollection<NotificationLog> NotificationLogList { get; set; } = [];
    public virtual ICollection<ShiftView> ShiftViewList { get; set; } = [];
}
