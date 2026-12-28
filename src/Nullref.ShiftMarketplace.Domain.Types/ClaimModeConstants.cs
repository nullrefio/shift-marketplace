namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// How a facility's shifts are claimed (decision D4). Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum ClaimModeConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Request")]
    [Description("The facility picks from the clinicians who asked. The default.")]
    Request = 1,

    [Display(Name = "Instant book")]
    [Description("First eligible claim wins.")]
    InstantBook = 2,
}
