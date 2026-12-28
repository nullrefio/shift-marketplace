namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A photo or PDF of a credential a clinician uploaded. It says what it claims to be (type, certification, discipline, state,
/// expiry) and waits for staff. Approving it writes the credential row the eligibility engine reads; the file itself is behind <c>IDocumentStore</c>.
/// </summary>
public class CredentialDocument : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int FileName = 200;
        public const int ContentType = 100;
        public const int State = 2;
        public const int Reason = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "CredentialDocumentClinician", columnIndex: 0)]
    public Guid ClinicianId { get; set; }

    [Required, EnumConstraint(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; set; }

    public CertificationConstants? Certification { get; set; }

    public DisciplineConstants? Discipline { get; set; }

    [MaxLength(MaxLengthValues.State)]
    public string? State { get; set; }

    /// <summary>The expiry the clinician says is on the document; the reviewer can correct it when approving.</summary>
    public DateOnly? ExpiresOn { get; set; }

    [Required, MaxLength(MaxLengthValues.FileName)]
    public string FileName { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.ContentType)]
    public string ContentType { get; set; } = string.Empty;

    [Required]
    public int SizeBytes { get; set; }

    /// <summary>Where the file is held (the key <c>IDocumentStore</c> was given).</summary>
    [Required]
    public Guid StorageKey { get; set; }

    [Required, EnumConstraint(typeof(CredentialDocumentStatusConstants))]
    [Indexed(name: "CredentialDocumentStatus", columnIndex: 0)]
    public CredentialDocumentStatusConstants Status { get; set; } = CredentialDocumentStatusConstants.Pending;

    [Required]
    public DateTime UploadedTimestamp { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public DateTime? ReviewedTimestamp { get; set; }

    [MaxLength(MaxLengthValues.Reason)]
    public string? RejectReason { get; set; }

    /// <summary>The credential row an approval wrote or renewed.</summary>
    public Guid? CredentialId { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
}
