namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// Whose worker filled a shift (decision P7). Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum WorkerSourceConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Agency")]
    [Description("A clinician of the agency, paid and billed by the agency.")]
    Agency = 1,

    [Display(Name = "Facility float pool")]
    [Description("A member of the facility's own float pool, paid by the facility. No agency bill or pay rate; the platform fee applies.")]
    FacilityFloatPool = 2,
}
