namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// Where an instant pay advance is (decision P9). Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum PayAdvanceStatusConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Requested")]
    [Description("The clinician asked for it; the payout has not gone out yet.")]
    Requested = 1,

    [Display(Name = "Paid")]
    [Description("Sent to the clinician's debit card.")]
    Paid = 2,

    [Display(Name = "Failed")]
    [Description("The payout was refused. The shifts are available to advance again.")]
    Failed = 3,
}
