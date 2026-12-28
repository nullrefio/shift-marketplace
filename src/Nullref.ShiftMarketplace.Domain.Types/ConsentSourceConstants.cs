namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// How a consent decision was made. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum ConsentSourceConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "In the app")]
    App = 1,

    [Display(Name = "By text")]
    Keyword = 2,
}
