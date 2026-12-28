namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// Booking to Timesheets hand-off: status, the external id once pushed, and the last error. One row per booking.
/// </summary>
public class TimesheetPush : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int ExternalId = 100;
        public const int LastError = 1000;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "TimesheetPushBooking", columnIndex: 0, isUnique: true)]
    public Guid BookingId { get; set; }

    [Required, EnumConstraint(typeof(TimesheetPushStatusConstants))]
    [Indexed]
    public TimesheetPushStatusConstants Status { get; set; } = TimesheetPushStatusConstants.Pending;

    /// <summary>Timesheets' id for the one-shift assignment.</summary>
    [MaxLength(MaxLengthValues.ExternalId)]
    public string? ExternalId { get; set; }

    [Required]
    public int AttemptCount { get; set; }

    public DateTime? LastAttemptTimestamp { get; set; }

    [MaxLength(MaxLengthValues.LastError)]
    public string? LastError { get; set; }

    // Navigation properties
    public virtual Booking Booking { get; set; }
}
