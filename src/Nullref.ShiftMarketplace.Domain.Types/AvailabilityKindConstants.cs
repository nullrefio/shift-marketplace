namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// A weekly window or a one-off blackout. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum AvailabilityKindConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Weekly")]
    Weekly = 1,

    [Display(Name = "Blackout")]
    Blackout = 2,
}
