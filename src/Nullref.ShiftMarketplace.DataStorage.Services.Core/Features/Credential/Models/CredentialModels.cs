using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Credential.Models;

/// <summary>A credential row of the Credential Vault stand-in (<c>clinician_credential_snapshot</c>). Removed when the real integration lands.</summary>
[ReadOnly(true)]
public class CredentialModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid CredentialId { get; internal set; }

    [Required]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; internal set; }

    [EnumDataType(typeof(CertificationConstants))]
    public CertificationConstants? Certification { get; internal set; }

    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants? Discipline { get; internal set; }

    [MaxLength(DbEntity.ClinicianCredentialSnapshot.MaxLengthValues.State)]
    public string? State { get; internal set; }

    [LocalDateRange]
    public LocalDate? ExpiresOn { get; internal set; }

    [Required]
    [EnumDataType(typeof(CredentialStatusConstants))]
    public CredentialStatusConstants Status { get; internal set; }

    [MaxLength(DbEntity.ClinicianCredentialSnapshot.MaxLengthValues.SourceNote)]
    public string? SourceNote { get; internal set; }
}

public class SaveCredentialModel : IValidatableObject, IModel
{
    [Required]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; set; }

    [EnumDataType(typeof(CertificationConstants))]
    public CertificationConstants? Certification { get; set; }

    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants? Discipline { get; set; }

    [MaxLength(DbEntity.ClinicianCredentialSnapshot.MaxLengthValues.State)]
    [AutoTrim]
    public string? State { get; set; }

    [LocalDateRange]
    public LocalDate? ExpiresOn { get; set; }

    [Required]
    [EnumDataType(typeof(CredentialStatusConstants))]
    public CredentialStatusConstants Status { get; set; }

    [MaxLength(DbEntity.ClinicianCredentialSnapshot.MaxLengthValues.SourceNote)]
    [AutoTrim]
    public string? SourceNote { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (CredentialType == CredentialTypeConstants.Unknown)
            yield return new ValidationResult("Choose a credential type.", [nameof(CredentialType)]);
        if (Status == CredentialStatusConstants.Unknown)
            yield return new ValidationResult("Choose a status.", [nameof(Status)]);
        if (CredentialType == CredentialTypeConstants.Certification && Certification is null)
            yield return new ValidationResult("Choose the certification.", [nameof(Certification)]);
        if (CredentialType is CredentialTypeConstants.StateLicense or CredentialTypeConstants.MultistateLicense
            && (Discipline is null || State is null || State.Length != 2))
            yield return new ValidationResult("A license needs a discipline and a two-letter state.", [nameof(State)]);
    }
}
