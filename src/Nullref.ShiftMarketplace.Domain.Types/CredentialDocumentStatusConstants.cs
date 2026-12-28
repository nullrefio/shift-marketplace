namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>Where an uploaded credential document stands. Stored as its underlying int; append, never renumber.</summary>
public enum CredentialDocumentStatusConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Waiting for review")]
    Pending = 1,

    [Display(Name = "Approved")]
    Approved = 2,

    [Display(Name = "Turned down")]
    Rejected = 3,
}
