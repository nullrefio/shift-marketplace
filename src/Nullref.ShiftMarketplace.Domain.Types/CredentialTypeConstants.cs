namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// The kind of credential a snapshot row (and Credential Vault) reports. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum CredentialTypeConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "State license")]
    StateLicense = 1,

    [Display(Name = "Multistate license")]
    [Description("A compact license valid in every member state.")]
    MultistateLicense = 2,

    [Display(Name = "Certification")]
    Certification = 3,

    [Display(Name = "Exclusion check")]
    ExclusionCheck = 4,
}
