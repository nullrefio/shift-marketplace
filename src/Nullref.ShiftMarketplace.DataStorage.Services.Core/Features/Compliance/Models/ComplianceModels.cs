using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Models;

/// <summary>The dates of a compliance export, on the facility's wall clock, both inclusive. At most a year.</summary>
public class ComplianceExportFilterModel : IValidatableObject, IModel
{
    public const int MaxDays = 366;

    [Required]
    [LocalDateRange]
    public LocalDate From { get; set; }

    [Required]
    [LocalDateRange]
    public LocalDate To { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (To < From)
            yield return new ValidationResult("The end date is before the start date.", [nameof(To)]);
        else if (Period.Between(From, To, PeriodUnits.Days).Days >= MaxDays)
            yield return new ValidationResult($"Choose a range of at most {MaxDays} days.", [nameof(To)]);
    }
}

/// <summary>One worked shift, with who worked it, what had been checked and who agreed to it.</summary>
[ReadOnly(true)]
public class ComplianceRowModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ShiftId { get; internal set; }

    [Required]
    public Guid BookingId { get; internal set; }

    [Required]
    public LocalDate ShiftDate { get; internal set; }

    [Required]
    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.Name)]
    public string UnitName { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime ScheduledStart { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime ScheduledEnd { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(ModelMaxLengthValues.PersonName)]
    public string ClinicianName { get; internal set; } = string.Empty;

    /// <summary>False for a booking made before the check was stored: <see cref="Credentials"/> is then empty and the page says so.</summary>
    [Required]
    public bool CredentialsRecorded { get; internal set; }

    /// <summary>The date the credentials were judged on (the last day the shift touches).</summary>
    public LocalDate? CredentialsValidOn { get; internal set; }

    /// <summary>Each credential that was valid on that date, one line each. Not today's status.</summary>
    [Required]
    public List<string> Credentials { get; internal set; } = [];

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime BookedAt { get; internal set; }

    /// <summary>Who approved the clinician: the facility user who accepted the request, or a note that the clinician claimed it directly.</summary>
    [Required]
    [MaxLength(ModelMaxLengthValues.UnboundedText)]
    public string ApprovedBy { get; internal set; } = string.Empty;

    [LocalDateTimeRange]
    public LocalDateTime? CheckedIn { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? CheckedOut { get; internal set; }
}
