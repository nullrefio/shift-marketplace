namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// Either a recurring weekly window (day of week plus minutes of the day, in the clinician's zone) or a one-off blackout (an instant range). A shift outside every weekly window, or inside a blackout, is not offered.
/// </summary>
public class ClinicianAvailability : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Note = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public Guid ClinicianId { get; set; }

    [Required, EnumConstraint(typeof(AvailabilityKindConstants))]
    public AvailabilityKindConstants Kind { get; set; }

    /// <summary>Weekly windows only.</summary>
    // Nullable on purpose, so no [EnumConstraint]: it rejects null (same finding as Timesheets InvoiceLine.RateType). Services only assign a real value or null.
    public DayOfWeekConstants? DayOfWeek { get; set; }

    /// <summary>Weekly windows only: minutes after local midnight.</summary>
    public int? StartMinuteOfDay { get; set; }

    /// <summary>Weekly windows only. A window ending at 1440 runs to midnight.</summary>
    public int? EndMinuteOfDay { get; set; }

    /// <summary>Blackouts only, UTC.</summary>
    public DateTime? BlackoutStartTimestamp { get; set; }

    /// <summary>Blackouts only, UTC.</summary>
    public DateTime? BlackoutEndTimestamp { get; set; }

    [MaxLength(MaxLengthValues.Note)]
    public string? Note { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
}
