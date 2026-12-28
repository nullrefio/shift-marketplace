using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Models;

/// <summary>A worked shift and the hours the facility is asked to confirm. Times are wall-clock in <see cref="TimeZoneId"/>.</summary>
[ReadOnly(true)]
public class SignOffItemModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid BookingId { get; internal set; }

    [Required]
    public Guid FacilityId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    public string FacilityName { get; internal set; } = string.Empty;

    [Required]
    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.Name)]
    public string UnitName { get; internal set; } = string.Empty;

    [Required]
    [MaxLength(ModelMaxLengthValues.PersonName)]
    public string ClinicianName { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Shift.MaxLengthValues.TimeZoneId)]
    public string TimeZoneId { get; internal set; } = string.Empty;

    /// <summary>The shift's own start and end.</summary>
    [Required]
    [LocalDateTimeRange]
    public LocalDateTime Start { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime End { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? CheckIn { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? CheckOut { get; internal set; }

    [Required]
    public int UnpaidBreakMinutes { get; internal set; }

    /// <summary>Hours the shift was scheduled for, less the break.</summary>
    [Required]
    public decimal ScheduledHours { get; internal set; }

    /// <summary>Hours between the clinician's check-in and check-out, less the break. Null when either is missing.</summary>
    public decimal? ClockedHours { get; internal set; }

    /// <summary>Hours that count: the signed-off times once there are some, otherwise the scheduled ones.</summary>
    [Required]
    public decimal BilledHours { get; internal set; }

    public int? CheckInDistanceMeters { get; internal set; }

    public int? CheckOutDistanceMeters { get; internal set; }

    [Required]
    public bool OutsideGeofence { get; internal set; }

    /// <summary>When the hours are confirmed for the facility if nobody does it first. Null once signed off.</summary>
    [LocalDateTimeRange]
    public LocalDateTime? AutoSignOn { get; internal set; }

    [Required]
    public bool IsSignedOff { get; internal set; }

    [Required]
    public bool SignedOffAutomatically { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? AdjustedStart { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? AdjustedEnd { get; internal set; }

    [MaxLength(DbEntity.Booking.MaxLengthValues.SignOffNote)]
    public string? SignOffNote { get; internal set; }
}

/// <summary>Confirms a shift's hours as they are, or with different start and end times and a note saying why.</summary>
public class SaveSignOffModel : IValidatableObject, IModel
{
    [LocalDateTimeRange]
    public LocalDateTime? Start { get; set; }

    [LocalDateTimeRange]
    public LocalDateTime? End { get; set; }

    [MaxLength(DbEntity.Booking.MaxLengthValues.SignOffNote)]
    [AutoTrim]
    public string? Note { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if ((Start is null) != (End is null))
            yield return new ValidationResult("Give both the start and the end, or neither.", [nameof(Start)]);

        if (Start is not null && End is not null)
        {
            if (End <= Start)
                yield return new ValidationResult("The end has to be after the start.", [nameof(End)]);
            else if ((End.Value.ToDateTimeUnspecified() - Start.Value.ToDateTimeUnspecified()).TotalHours > 24)
                yield return new ValidationResult("A shift cannot run longer than 24 hours.", [nameof(End)]);
            if (string.IsNullOrWhiteSpace(Note))
                yield return new ValidationResult("Say why the hours changed.", [nameof(Note)]);
        }
    }
}
