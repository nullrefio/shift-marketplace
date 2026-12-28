namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// The state of a booking's hand-off to Timesheets. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum TimesheetPushStatusConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Pending")]
    Pending = 1,

    [Display(Name = "Sent")]
    Sent = 2,

    [Display(Name = "Failed")]
    Failed = 3,
}
