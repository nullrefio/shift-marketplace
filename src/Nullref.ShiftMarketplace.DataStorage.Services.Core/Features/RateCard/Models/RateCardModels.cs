using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.RateCard.Models;

/// <summary>
/// A bill and pay rate for a facility, discipline and shift type. <see cref="BillRate"/> is null for a caller without
/// <c>BillRateView</c> (clinicians) and <see cref="PayRate"/> is null for one without <c>PayRateView</c> (facility users).
/// </summary>
[ReadOnly(true)]
public class RateCardModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid RateCardId { get; internal set; }

    [Required]
    public Guid FacilityId { get; internal set; }

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; internal set; }

    [Required]
    [EnumDataType(typeof(ShiftTypeConstants))]
    public ShiftTypeConstants ShiftType { get; internal set; }

    public decimal? BillRate { get; internal set; }

    public decimal? PayRate { get; internal set; }

    [Required]
    [LocalDateRange]
    public LocalDate EffectiveFrom { get; internal set; }

    [LocalDateRange]
    public LocalDate? EffectiveTo { get; internal set; }
}

public class SaveRateCardModel : IValidatableObject, IModel
{
    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; set; }

    [Required]
    [EnumDataType(typeof(ShiftTypeConstants))]
    public ShiftTypeConstants ShiftType { get; set; }

    [Required]
    [Range(0.01, 10000)]
    public decimal BillRate { get; set; }

    [Required]
    [Range(0.01, 10000)]
    public decimal PayRate { get; set; }

    [Required]
    [LocalDateRange]
    public LocalDate EffectiveFrom { get; set; }

    /// <summary>Inclusive. Null for open-ended.</summary>
    [LocalDateRange]
    public LocalDate? EffectiveTo { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Discipline == DisciplineConstants.Unknown)
            yield return new ValidationResult("Choose a discipline.", [nameof(Discipline)]);
        if (ShiftType == ShiftTypeConstants.Unknown)
            yield return new ValidationResult("Choose a shift type.", [nameof(ShiftType)]);
        if (PayRate > BillRate)
            yield return new ValidationResult("The pay rate cannot be higher than the bill rate.", [nameof(PayRate)]);
        if (EffectiveTo is not null && EffectiveTo < EffectiveFrom)
            yield return new ValidationResult("The end date is before the start date.", [nameof(EffectiveTo)]);
    }
}
