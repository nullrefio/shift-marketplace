using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Clinician.Models;

[ReadOnly(true)]
public class ClinicianModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    public Guid? AppUserId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName)]
    public string FirstName { get; internal set; } = string.Empty;

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.LastName)]
    public string LastName { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Email)]
    public string? Email { get; internal set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Phone)]
    public string? Phone { get; internal set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Npi)]
    public string? Npi { get; internal set; }

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; internal set; }

    [Required]
    [EnumDataType(typeof(WorkerTypeConstants))]
    public WorkerTypeConstants WorkerType { get; internal set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.HomePostalCode)]
    public string? HomePostalCode { get; internal set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.HomeState)]
    public string? HomeState { get; internal set; }

    public double? HomeLatitude { get; internal set; }

    public double? HomeLongitude { get; internal set; }

    [Required]
    public int TravelRadiusMiles { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.TimeZoneId)]
    public string TimeZoneId { get; internal set; } = string.Empty;

    /// <summary>0-100. Recalculated from reliability events and ratings.</summary>
    [Required]
    public decimal ReliabilityScore { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }

    /// <summary>When the clinician finished onboarding; null while they have not.</summary>
    public DateTime? OnboardedUtc { get; internal set; }
}

/// <summary>Create or update a clinician. The proof of concept employs clinicians as W-2 per diem staff only (docs/worker-model.md).</summary>
public class SaveClinicianModel : IValidatableObject, IModel
{
    /// <summary>Link an existing account that has the Clinician role. One account per clinician.</summary>
    public Guid? AppUserId { get; set; }

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName)]
    [AutoTrim]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.LastName)]
    [AutoTrim]
    public string LastName { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.Email)]
    [AutoTrim]
    public string? Email { get; set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Phone)]
    [AutoTrim]
    public string? Phone { get; set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Npi)]
    [AutoTrim]
    public string? Npi { get; set; }

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; set; }

    [Required]
    [EnumDataType(typeof(WorkerTypeConstants))]
    public WorkerTypeConstants WorkerType { get; set; } = WorkerTypeConstants.W2;

    [MaxLength(DbEntity.Clinician.MaxLengthValues.HomePostalCode)]
    [AutoTrim]
    public string? HomePostalCode { get; set; }

    /// <summary>Two-letter state of the primary residence: the home state of a multistate license.</summary>
    [MaxLength(DbEntity.Clinician.MaxLengthValues.HomeState)]
    [AutoTrim]
    public string? HomeState { get; set; }

    [Range(-90, 90)]
    public double? HomeLatitude { get; set; }

    [Range(-180, 180)]
    public double? HomeLongitude { get; set; }

    [Required]
    [Range(1, 500)]
    public int TravelRadiusMiles { get; set; } = 25;

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.TimeZoneId)]
    [AutoTrim]
    public string TimeZoneId { get; set; } = "America/New_York";

    [Required]
    public bool IsActive { get; set; } = true;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Discipline == DisciplineConstants.Unknown)
            yield return new ValidationResult("Choose a discipline.", [nameof(Discipline)]);

        if (WorkerType != WorkerTypeConstants.W2)
            yield return new ValidationResult("Only W-2 per diem clinicians are supported (docs/worker-model.md).", [nameof(WorkerType)]);

        if (Npi is not null && (Npi.Length != 10 || !Npi.All(char.IsDigit)))
            yield return new ValidationResult("An NPI is ten digits.", [nameof(Npi)]);

        if (HomeState is not null && HomeState.Length != 2)
            yield return new ValidationResult("Use the two-letter state code.", [nameof(HomeState)]);

        if (DateTimeZoneProviders.Tzdb.GetZoneOrNull(TimeZoneId) is null)
            yield return new ValidationResult("That is not a known IANA time zone.", [nameof(TimeZoneId)]);

        if ((HomeLatitude is null) != (HomeLongitude is null))
            yield return new ValidationResult("Give both coordinates or neither.", [nameof(HomeLatitude)]);
    }
}
