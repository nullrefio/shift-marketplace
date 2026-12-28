using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Models;

/// <summary>An uploaded credential file and where its review stands. The file itself is fetched separately.</summary>
[ReadOnly(true)]
public class CredentialDocumentModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid DocumentId { get; internal set; }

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

    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants? Discipline { get; internal set; }

    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.State)]
    public string? State { get; internal set; }

    [LocalDateRange]
    public LocalDate? ExpiresOn { get; internal set; }

    [Required, MaxLength(DbEntity.CredentialDocument.MaxLengthValues.FileName)]
    public string FileName { get; internal set; } = string.Empty;

    [Required, MaxLength(DbEntity.CredentialDocument.MaxLengthValues.ContentType)]
    public string ContentType { get; internal set; } = string.Empty;

    [Required]
    public int SizeBytes { get; internal set; }

    [Required]
    [EnumDataType(typeof(CredentialDocumentStatusConstants))]
    public CredentialDocumentStatusConstants Status { get; internal set; }

    [Required]
    public DateTime UploadedUtc { get; internal set; }

    public DateTime? ReviewedUtc { get; internal set; }

    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.Reason)]
    public string? RejectReason { get; internal set; }
}

/// <summary>A document's bytes, for a download. Not part of the API's JSON: the controller returns it as a file.</summary>
public sealed class DocumentFileModel
{
    public string FileName { get; internal set; } = string.Empty;
    public string ContentType { get; internal set; } = string.Empty;
    public byte[] Content { get; internal set; } = [];
}

/// <summary>A clinician's upload: what the credential is and the file, as base64 text.</summary>
public class CreateCredentialDocumentModel : IValidatableObject, IModel
{
    [Required]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; set; }

    [EnumDataType(typeof(CertificationConstants))]
    public CertificationConstants? Certification { get; set; }

    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants? Discipline { get; set; }

    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.State)]
    [AutoTrim]
    public string? State { get; set; }

    [LocalDateRange]
    public LocalDate? ExpiresOn { get; set; }

    [Required, MaxLength(DbEntity.CredentialDocument.MaxLengthValues.FileName)]
    [AutoTrim]
    public string FileName { get; set; } = string.Empty;

    /// <summary>The file, base64 encoded: a PDF, PNG or JPEG of at most 5 MB.</summary>
    [Required, MaxLength(DocumentFiles.MaxBase64Length)]
    public string ContentBase64 { get; set; } = string.Empty;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (CredentialType == CredentialTypeConstants.Unknown)
            yield return new ValidationResult("Choose what kind of credential this is.", [nameof(CredentialType)]);
        if (CredentialType == CredentialTypeConstants.Certification && Certification is null)
            yield return new ValidationResult("Choose the certification.", [nameof(Certification)]);
        if (CredentialType is CredentialTypeConstants.StateLicense or CredentialTypeConstants.MultistateLicense
            && (Discipline is null || State is null || State.Length != 2))
            yield return new ValidationResult("A license needs a discipline and a two-letter state.", [nameof(State)]);
        if (CredentialType is CredentialTypeConstants.StateLicense or CredentialTypeConstants.MultistateLicense or CredentialTypeConstants.Certification && ExpiresOn is null)
            yield return new ValidationResult("Enter the expiry date shown on the document.", [nameof(ExpiresOn)]);
        if (string.IsNullOrWhiteSpace(FileName))
            yield return new ValidationResult("The file needs a name.", [nameof(FileName)]);
    }
}

/// <summary>Approving a document: the expiry the reviewer read on it, which replaces what the clinician typed.</summary>
public class SaveCredentialApprovalModel : IValidatableObject, IModel
{
    [LocalDateRange]
    public LocalDate? ExpiresOn { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

/// <summary>Turning a document down: the clinician is told why.</summary>
public class SaveCredentialRejectionModel : IValidatableObject, IModel
{
    [Required, MaxLength(DbEntity.CredentialDocument.MaxLengthValues.Reason)]
    [AutoTrim]
    public string Reason { get; set; } = string.Empty;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Reason))
            yield return new ValidationResult("Say why, so the clinician can fix it.", [nameof(Reason)]);
    }
}

/// <summary>The review queue's filter. No status means waiting for review.</summary>
public class CredentialReviewFilterModel : IValidatableObject, IModel
{
    [EnumDataType(typeof(CredentialDocumentStatusConstants))]
    public CredentialDocumentStatusConstants? Status { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
