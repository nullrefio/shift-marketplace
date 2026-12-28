namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// What feeds a clinician's reliability score (decision D9). Append-only facts. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum ReliabilityEventConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Late cancel")]
    [Description("Cancelled inside the facility's window.")]
    LateCancel = 1,

    [Display(Name = "No-show")]
    NoShow = 2,

    [Display(Name = "Late check-in")]
    LateCheckIn = 3,
}
