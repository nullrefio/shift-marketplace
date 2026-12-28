namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// Where a shift is in its life. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum ShiftStatusConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Draft")]
    [Description("Being written; not visible to clinicians.")]
    Draft = 1,

    [Display(Name = "Open")]
    [Description("Posted and offered to eligible clinicians.")]
    Open = 2,

    [Display(Name = "Filled")]
    [Description("A clinician is booked.")]
    Filled = 3,

    [Display(Name = "In progress")]
    [Description("The booked clinician has checked in.")]
    InProgress = 4,

    [Display(Name = "Completed")]
    [Description("Worked and checked out; handed to Timesheets.")]
    Completed = 5,

    [Display(Name = "Cancelled")]
    [Description("Withdrawn by the facility or staff.")]
    Cancelled = 6,

    [Display(Name = "Unfilled")]
    [Description("The shift started with nobody booked.")]
    Unfilled = 7,
}
