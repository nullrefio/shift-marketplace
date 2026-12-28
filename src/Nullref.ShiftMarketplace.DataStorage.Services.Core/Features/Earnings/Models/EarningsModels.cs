using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Models;

/// <summary>One shift's pay for the clinician.</summary>
[ReadOnly(true)]
public class EarningLineModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid BookingId { get; internal set; }

    [Required]
    public Guid ShiftId { get; internal set; }

    [Required, MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    public string FacilityName { get; internal set; } = string.Empty;

    [Required, MaxLength(DbEntity.FacilityUnit.MaxLengthValues.Name)]
    public string UnitName { get; internal set; } = string.Empty;

    [Required]
    public LocalDateTime Start { get; internal set; }

    [Required]
    public decimal Hours { get; internal set; }

    [Required]
    public decimal PayRate { get; internal set; }

    [Required]
    public decimal Incentive { get; internal set; }

    /// <summary>Pay rate times hours, plus the incentive.</summary>
    [Required]
    public decimal Pay { get; internal set; }

    [Required]
    [EnumDataType(typeof(EarningStatusConstants))]
    public EarningStatusConstants Status { get; internal set; }

    /// <summary>What has been taken early on this shift.</summary>
    [Required]
    public decimal AdvancedAmount { get; internal set; }

    /// <summary>True when it can go into an instant pay request now.</summary>
    [Required]
    public bool CanAdvance { get; internal set; }

    /// <summary>The most that could be advanced on it.</summary>
    [Required]
    public decimal AdvanceLimit { get; internal set; }
}

[ReadOnly(true)]
public class EarningsPeriodModel : AbstractValidatableModel, IModel
{
    /// <summary>Week, Month or YearToDate.</summary>
    [Required]
    public string Period { get; internal set; } = string.Empty;

    [Required]
    public LocalDate From { get; internal set; }

    [Required]
    public LocalDate To { get; internal set; }

    [Required]
    public int Shifts { get; internal set; }

    [Required]
    public decimal Hours { get; internal set; }

    [Required]
    public decimal Pay { get; internal set; }
}

/// <summary>Pay that can be taken early, and on what terms.</summary>
[ReadOnly(true)]
public class InstantPayModel : AbstractValidatableModel, IModel
{
    /// <summary>Signed-off shifts that can go into a request.</summary>
    [Required]
    public int EligibleShifts { get; internal set; }

    /// <summary>Their pay in total.</summary>
    [Required]
    public decimal EligiblePay { get; internal set; }

    /// <summary>The most that can be taken now: 70% of the pay on those shifts.</summary>
    [Required]
    public decimal MaxAdvance { get; internal set; }

    [Required]
    public decimal LimitPercent { get; internal set; }

    [Required]
    public decimal Fee { get; internal set; }

    [Required]
    public decimal MinimumAdvance { get; internal set; }

    [Required, MaxLength(DbEntity.Clinician.MaxLengthValues.PayoutDestination)]
    public string Destination { get; internal set; } = string.Empty;
}

[ReadOnly(true)]
public class PayAdvanceModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid PayAdvanceId { get; internal set; }

    [Required]
    public decimal Amount { get; internal set; }

    [Required]
    public decimal Fee { get; internal set; }

    /// <summary>What reaches the clinician: the advance less the fee.</summary>
    [Required]
    public decimal NetAmount { get; internal set; }

    [Required]
    [EnumDataType(typeof(PayAdvanceStatusConstants))]
    public PayAdvanceStatusConstants Status { get; internal set; }

    [Required]
    public DateTime RequestedUtc { get; internal set; }

    public DateTime? PaidUtc { get; internal set; }

    [Required, MaxLength(DbEntity.PayAdvance.MaxLengthValues.DestinationLabel)]
    public string Destination { get; internal set; } = string.Empty;

    [Required]
    public int Shifts { get; internal set; }
}

/// <summary>A clinician's pay: what they have earned, what is coming, shift by shift, and what they can take early.</summary>
[ReadOnly(true)]
public class EarningsModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    public LocalDate AsOf { get; internal set; }

    [Required]
    public List<EarningsPeriodModel> Periods { get; internal set; } = [];

    /// <summary>Booked shifts that have not been worked yet.</summary>
    [Required]
    public int UpcomingShifts { get; internal set; }

    [Required]
    public decimal UpcomingPay { get; internal set; }

    /// <summary>The latest 60 shifts, newest first; upcoming ones first.</summary>
    [Required]
    public List<EarningLineModel> Lines { get; internal set; } = [];

    [Required]
    public InstantPayModel InstantPay { get; internal set; } = new();

    /// <summary>The latest ten advances, newest first.</summary>
    [Required]
    public List<PayAdvanceModel> Advances { get; internal set; } = [];
}

/// <summary>Which shifts to take pay on early. Empty means every shift that can be.</summary>
public class RequestPayAdvanceModel : IValidatableObject, IModel
{
    [MaxLength(60)]
    public List<Guid>? BookingIds { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (BookingIds is { Count: > 0 } && BookingIds.Distinct().Count() != BookingIds.Count)
            yield return new ValidationResult("Each shift can be listed once.", [nameof(BookingIds)]);
    }
}
