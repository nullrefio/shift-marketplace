using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Availability.Models;

/// <summary>A recurring weekly window (in the clinician's zone) or a one-off blackout (local date-times in the clinician's zone).</summary>
[ReadOnly(true)]
public class AvailabilityModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid AvailabilityId { get; internal set; }

    [Required]
    [EnumDataType(typeof(AvailabilityKindConstants))]
    public AvailabilityKindConstants Kind { get; internal set; }

    [EnumDataType(typeof(DayOfWeekConstants))]
    public DayOfWeekConstants? DayOfWeek { get; internal set; }

    public int? StartMinuteOfDay { get; internal set; }

    public int? EndMinuteOfDay { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? BlackoutStart { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? BlackoutEnd { get; internal set; }

    [MaxLength(DbEntity.ClinicianAvailability.MaxLengthValues.Note)]
    public string? Note { get; internal set; }
}

public class SaveAvailabilityModel : IValidatableObject, IModel
{
    [Required]
    [EnumDataType(typeof(AvailabilityKindConstants))]
    public AvailabilityKindConstants Kind { get; set; }

    [EnumDataType(typeof(DayOfWeekConstants))]
    public DayOfWeekConstants? DayOfWeek { get; set; }

    [Range(0, 1439)]
    public int? StartMinuteOfDay { get; set; }

    [Range(1, 1440)]
    public int? EndMinuteOfDay { get; set; }

    [LocalDateTimeRange]
    public LocalDateTime? BlackoutStart { get; set; }

    [LocalDateTimeRange]
    public LocalDateTime? BlackoutEnd { get; set; }

    [MaxLength(DbEntity.ClinicianAvailability.MaxLengthValues.Note)]
    [AutoTrim]
    public string? Note { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Kind == AvailabilityKindConstants.Weekly)
        {
            if (DayOfWeek is null or DayOfWeekConstants.Unknown)
                yield return new ValidationResult("Choose a day of the week.", [nameof(DayOfWeek)]);
            if (StartMinuteOfDay is null || EndMinuteOfDay is null || EndMinuteOfDay <= StartMinuteOfDay)
                yield return new ValidationResult("The window must end after it starts.", [nameof(EndMinuteOfDay)]);
        }
        else if (Kind == AvailabilityKindConstants.Blackout)
        {
            if (BlackoutStart is null || BlackoutEnd is null || BlackoutEnd <= BlackoutStart)
                yield return new ValidationResult("The blackout must end after it starts.", [nameof(BlackoutEnd)]);
        }
        else
        {
            yield return new ValidationResult("Choose weekly or blackout.", [nameof(Kind)]);
        }
    }
}
