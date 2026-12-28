namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// The push transport a <c>device_token</c> belongs to. Only <c>Web</c> registers anything in the POC (no mobile app yet). Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum DevicePlatformConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Android")]
    Android = 1,

    [Display(Name = "iOS")]
    Ios = 2,

    [Display(Name = "Web")]
    Web = 3,
}
