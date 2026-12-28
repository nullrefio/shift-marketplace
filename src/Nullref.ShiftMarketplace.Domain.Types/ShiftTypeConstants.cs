namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// The part of the day a shift covers; rate cards are priced per shift type. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum ShiftTypeConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Day")]
    Day = 1,

    [Display(Name = "Evening")]
    Evening = 2,

    [Display(Name = "Night")]
    Night = 3,
}
