namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>Where a shift swap stands. Stored as its underlying int; append, never renumber.</summary>
public enum SwapStatusConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    /// <summary>Offered to eligible clinicians; nobody has taken it.</summary>
    [Display(Name = "Offered")]
    Open = 1,

    /// <summary>A colleague took it and the facility has to approve.</summary>
    [Display(Name = "Waiting for the facility")]
    PendingApproval = 2,

    [Display(Name = "Swapped")]
    Completed = 3,

    /// <summary>The clinician took the offer back, or the shift started before anyone took it.</summary>
    [Display(Name = "Withdrawn")]
    Cancelled = 4,
}
