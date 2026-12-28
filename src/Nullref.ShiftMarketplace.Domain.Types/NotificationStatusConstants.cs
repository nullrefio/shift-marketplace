namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// What happened to a notification. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum NotificationStatusConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Sent")]
    Sent = 1,

    [Display(Name = "Skipped")]
    [Description("A kill switch was off, or the daily throttle held.")]
    Skipped = 2,

    [Display(Name = "Failed")]
    Failed = 3,

    [Display(Name = "Queued")]
    [Description("Written to the outbox and waiting to go out (quiet hours, or the next delivery run).")]
    Queued = 4,

    [Display(Name = "Delivered")]
    [Description("The provider confirmed the message reached the recipient.")]
    Delivered = 5,
}
