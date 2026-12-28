namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A booked clinician's offer to hand a shift to a colleague. While the swap is open or waiting for the facility the original
/// booking stays active; on completion it becomes <see cref="BookingStatusConstants.SwappedOut"/> and the taker gets a booking of their own.
/// At most one open or waiting swap per booking.
/// </summary>
public class ShiftSwap : AuditableEntityBase
{
    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    /// <summary>The booking being given away.</summary>
    [Required]
    public Guid BookingId { get; set; }

    [Required]
    [Indexed(name: "ShiftSwapShiftStatus", columnIndex: 0)]
    public Guid ShiftId { get; set; }

    [Required]
    public Guid OfferedByClinicianId { get; set; }

    [Required]
    [Indexed(name: "ShiftSwapShiftStatus", columnIndex: 1)]
    public SwapStatusConstants Status { get; set; } = SwapStatusConstants.Open;

    [MaxLength(MaxLengthValues.Note)]
    public string? Note { get; set; }

    [Required]
    public DateTime OfferedTimestamp { get; set; }

    /// <summary>Who took it; set once a colleague takes it.</summary>
    public Guid? TakerClinicianId { get; set; }

    public DateTime? TakenTimestamp { get; set; }

    /// <summary>When the swap finished: approved, or withdrawn.</summary>
    public DateTime? DecidedTimestamp { get; set; }

    /// <summary>The taker's booking, once the swap is completed.</summary>
    public Guid? NewBookingId { get; set; }

    // Navigation properties
    public virtual Booking Booking { get; set; }
    public virtual Shift Shift { get; set; }
    public virtual Clinician OfferedByClinician { get; set; }
    public virtual Clinician? TakerClinician { get; set; }

    public readonly struct MaxLengthValues
    {
        public const int Note = 500;
    }
}
