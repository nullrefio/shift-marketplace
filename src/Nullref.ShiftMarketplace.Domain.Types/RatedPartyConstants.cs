namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// Who a shift rating is about. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum RatedPartyConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Clinician")]
    Clinician = 1,

    [Display(Name = "Facility")]
    Facility = 2,
}
