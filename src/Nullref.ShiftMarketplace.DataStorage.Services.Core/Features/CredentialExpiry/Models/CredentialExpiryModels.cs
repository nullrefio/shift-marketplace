using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Paging.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Models;

/// <summary>How far ahead the radar looks, which discipline to show, and the page. The summary ignores the paging.</summary>
public class CredentialExpiryFilterModel : ListFilterModel, IValidatableObject
{
    /// <summary>30, 60 or 90.</summary>
    [Range(30, 90)]
    public int Days { get; set; } = 90;

    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants? Discipline { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Days is not (30 or 60 or 90))
            yield return new ValidationResult("Look 30, 60 or 90 days ahead.", [nameof(Days)]);
    }
}

/// <summary>One credential that runs out soon.</summary>
[ReadOnly(true)]
public class CredentialExpiryRowModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(MappedField = nameof(DbEntity.ClinicianCredentialSnapshot.Id), AppendLast = true)]
    public Guid CredentialSnapshotId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required, MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName + DbEntity.Clinician.MaxLengthValues.LastName + 1)]
    public string ClinicianName { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants ClinicianDiscipline { get; internal set; }

    [Required]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; internal set; }

    [EnumDataType(typeof(CertificationConstants))]
    public CertificationConstants? Certification { get; internal set; }

    [MaxLength(DbEntity.ClinicianCredentialSnapshot.MaxLengthValues.State)]
    public string? State { get; internal set; }

    [Required]
    [Sortable(MappedField = nameof(DbEntity.ClinicianCredentialSnapshot.ExpiresOn), IsDefault = true)]
    public LocalDate ExpiresOn { get; internal set; }

    /// <summary>Negative once it has run out.</summary>
    [Required]
    public int DaysLeft { get; internal set; }

    /// <summary>Confirmed shifts that start after the credential runs out, which the clinician could not work.</summary>
    [Required]
    public int ShiftsAtRisk { get; internal set; }
}

/// <summary>The counts above the list. They cover every credential the filter matches, not just the page on screen.</summary>
[ReadOnly(true)]
public class CredentialExpiryModel : AbstractValidatableModel, IModel
{
    [Required]
    public int Within30 { get; internal set; }

    [Required]
    public int Within60 { get; internal set; }

    [Required]
    public int Within90 { get; internal set; }

    [Required]
    public int ShiftsAtRisk { get; internal set; }
}
