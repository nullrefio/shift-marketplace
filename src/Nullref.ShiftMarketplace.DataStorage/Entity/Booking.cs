namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// The clinician booked onto a shift. At most one active booking (Confirmed, CheckedIn or Completed) exists per shift: a filtered unique index enforces it (decision D6).
/// </summary>
public class Booking : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        /// <summary>A clinician holds a handful of credentials at roughly 150 characters each.</summary>
        public const int EligibilitySnapshot = 8000;
        public const int SignOffNote = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "BookingShiftStatus", columnIndex: 0)]
    public Guid ShiftId { get; set; }

    [Required]
    [Indexed(name: "BookingClinicianStatus", columnIndex: 0)]
    public Guid ClinicianId { get; set; }

    [Required, EnumConstraint(typeof(BookingStatusConstants))]
    [Indexed(name: "BookingShiftStatus", columnIndex: 1)]
    [Indexed(name: "BookingClinicianStatus", columnIndex: 1)]
    public BookingStatusConstants Status { get; set; } = BookingStatusConstants.Confirmed;

    [Required]
    public DateTime BookedTimestamp { get; set; }

    /// <summary>Time only; no location in the POC.</summary>
    public DateTime? CheckInTimestamp { get; set; }

    public DateTime? CheckOutTimestamp { get; set; }

    public DateTime? CancelledTimestamp { get; set; }

    // Nullable on purpose, so no [EnumConstraint]: it rejects null (same finding as Timesheets InvoiceLine.RateType). Services only assign a real value or null.
    public CancellationReasonConstants? CancellationReason { get; set; }

    /// <summary>The facility cancellation fee line (decision D9). Zero when none.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal CancellationFeeAmount { get; set; } = 0m;

    public DateTime? ReminderSentTimestamp { get; set; }

    /// <summary>When the 24-hour eligibility re-check last ran, so the job is idempotent.</summary>
    public DateTime? EligibilityRecheckTimestamp { get; set; }

    /// <summary>
    /// The eligibility result at the moment of booking, as JSON: each credential checked and the date it was valid to. The compliance
    /// export reads this, so it shows what was valid on the shift date and not what is true today. Null on bookings made before it existed.
    /// </summary>
    [MaxLength(MaxLengthValues.EligibilitySnapshot)]
    public string? EligibilitySnapshotJson { get; set; }

    /// <summary>Agency, or the facility's own float pool (decision P7): a pool booking carries no agency bill or pay rate and goes to no timesheet system.</summary>
    [Required, EnumConstraint(typeof(WorkerSourceConstants))]
    public WorkerSourceConstants WorkerSource { get; set; } = WorkerSourceConstants.Agency;

    /// <summary>
    /// When the facility confirmed the worked hours, or when they were confirmed for it after 48 hours (step 39). Instant pay (step 35) and the
    /// Timesheets hand-off both wait for it. Null until then.
    /// </summary>
    public DateTime? SignedOffTimestamp { get; set; }

    /// <summary>The facility user who signed the hours off. Null when nobody did (the sweep signed them off, or the booking predates sign-off).</summary>
    public Guid? SignedOffByUserId { get; set; }

    /// <summary>True when the hours were signed off by the 48 hour sweep instead of a person.</summary>
    [Required]
    public bool SignedOffAutomatically { get; set; }

    /// <summary>Start of the hours the facility signed off when they differ from the shift's. Null bills the shift's own times.</summary>
    public DateTime? AdjustedStartTimestamp { get; set; }

    public DateTime? AdjustedEndTimestamp { get; set; }

    /// <summary>Why the hours were adjusted. Shown to the clinician.</summary>
    [MaxLength(MaxLengthValues.SignOffNote)]
    public string? SignOffNote { get; set; }

    /// <summary>Where the clinician was when they checked in and out, and how far that is from the facility, in meters (step 39). Null when no location was shared.</summary>
    public double? CheckInLatitude { get; set; }

    public double? CheckInLongitude { get; set; }

    public int? CheckInDistanceMeters { get; set; }

    public double? CheckOutLatitude { get; set; }

    public double? CheckOutLongitude { get; set; }

    public int? CheckOutDistanceMeters { get; set; }

    /// <summary>True when the clinician was outside the facility's check-in radius when they checked in or out, and chose to go on.</summary>
    [Required]
    public bool OutsideGeofence { get; set; }

    /// <summary>The request this booking came from, in request mode.</summary>
    public Guid? SourceRequestId { get; set; }

    // Navigation properties
    public virtual Shift Shift { get; set; }
    public virtual Clinician Clinician { get; set; }
    public virtual ICollection<ReliabilityEvent> ReliabilityEventList { get; set; } = [];
    public virtual ICollection<ShiftRating> ShiftRatingList { get; set; } = [];
    public virtual ICollection<TimesheetPush> TimesheetPushList { get; set; } = [];
}
