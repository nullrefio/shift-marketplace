namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// The status Credential Vault reports for a credential. Exclusion outcomes map in: <c>Clear</c> is <c>Current</c>, <c>Listed</c> is
/// <c>Excluded</c>, <c>ManualReviewNeeded</c> is <c>Pending</c>. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum CredentialStatusConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Current")]
    Current = 1,

    [Display(Name = "Pending")]
    Pending = 2,

    [Display(Name = "Expired")]
    Expired = 3,

    [Display(Name = "Revoked")]
    Revoked = 4,

    [Display(Name = "Excluded")]
    Excluded = 5,
}
