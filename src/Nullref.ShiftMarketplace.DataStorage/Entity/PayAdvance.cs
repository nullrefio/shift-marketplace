namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// Instant pay (decision P9): part of the pay for signed-off shifts, taken before payroll. The payroll system nets it off later
/// (stub TIMESHEETS-ADVANCE); the payout is simulated (stub PAYOUT-PROVIDER). The clinician receives <see cref="Amount"/> less <see cref="Fee"/>.
/// </summary>
public class PayAdvance : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int DestinationLabel = 100;
        public const int ProviderReference = 100;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "PayAdvanceClinicianRequested", columnIndex: 0)]
    public Guid ClinicianId { get; set; }

    /// <summary>The advance, before the fee.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal Amount { get; set; }

    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal Fee { get; set; }

    [Required, EnumConstraint(typeof(PayAdvanceStatusConstants))]
    [Indexed(name: "PayAdvanceStatus", columnIndex: 0)]
    public PayAdvanceStatusConstants Status { get; set; } = PayAdvanceStatusConstants.Requested;

    [Required]
    [Indexed(name: "PayAdvanceClinicianRequested", columnIndex: 1)]
    public DateTime RequestedTimestamp { get; set; }

    public DateTime? PaidTimestamp { get; set; }

    /// <summary>Where it goes, as the clinician sees it, for example "Debit card ending 4242".</summary>
    [Required, MaxLength(MaxLengthValues.DestinationLabel)]
    public string DestinationLabel { get; set; } = string.Empty;

    /// <summary>The payout provider's reference once paid.</summary>
    [MaxLength(MaxLengthValues.ProviderReference)]
    public string? ProviderReference { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
    public virtual ICollection<PayAdvanceBooking> BookingList { get; set; } = new List<PayAdvanceBooking>();
}

/// <summary>One booking inside an advance. Unique on the booking, so a shift is advanced at most once (a failed advance's rows are removed).</summary>
public class PayAdvanceBooking : AuditableEntityBase
{
    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "PayAdvanceBookingAdvance", columnIndex: 0)]
    public Guid PayAdvanceId { get; set; }

    [Required]
    [Indexed(name: "PayAdvanceBookingBooking", columnIndex: 0, isUnique: true)]
    public Guid BookingId { get; set; }

    /// <summary>The booking's gross pay when it was advanced.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal PayAmount { get; set; }

    /// <summary>The part of it advanced.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal AdvanceAmount { get; set; }

    // Navigation properties
    public virtual PayAdvance PayAdvance { get; set; }
    public virtual Booking Booking { get; set; }
}
