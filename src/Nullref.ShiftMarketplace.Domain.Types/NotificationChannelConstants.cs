namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// How a notification is delivered (decision D10). Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum NotificationChannelConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Log only")]
    Log = 1,

    [Display(Name = "Email")]
    Email = 2,

    [Display(Name = "Push")]
    Push = 3,

    [Display(Name = "Text message")]
    Sms = 4,

    [Display(Name = "In app")]
    InApp = 5,
}
