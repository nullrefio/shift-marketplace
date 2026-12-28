namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// The state of a clinician's request for a request-mode shift. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum ShiftRequestStatusConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Pending")]
    Pending = 1,

    [Display(Name = "Accepted")]
    Accepted = 2,

    [Display(Name = "Declined")]
    Declined = 3,

    [Display(Name = "Withdrawn")]
    Withdrawn = 4,
}
