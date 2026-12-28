namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// The state of a booking. <c>Confirmed</c>, <c>CheckedIn</c> and <c>Completed</c> (1, 2, 3) are the <b>active</b> states: the filtered
/// unique index on <c>booking.shift_id</c> is written against those three integers (see BookingConfiguration), so they must not be
/// renumbered. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum BookingStatusConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Confirmed")]
    Confirmed = 1,

    [Display(Name = "Checked in")]
    CheckedIn = 2,

    [Display(Name = "Completed")]
    Completed = 3,

    [Display(Name = "Cancelled by clinician")]
    CancelledByClinician = 4,

    [Display(Name = "Cancelled by facility")]
    CancelledByFacility = 5,

    [Display(Name = "No-show")]
    NoShow = 6,

    /// <summary>The clinician gave the shift to a colleague. Not an active state, so the colleague's booking can take the shift; no reliability penalty.</summary>
    [Display(Name = "Swapped out")]
    SwappedOut = 7,
}
