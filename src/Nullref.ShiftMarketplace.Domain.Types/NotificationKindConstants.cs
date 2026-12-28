namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// Why a notification was sent. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum NotificationKindConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Shift offered")]
    ShiftOffered = 1,

    [Display(Name = "Claim confirmed")]
    ClaimConfirmed = 2,

    [Display(Name = "Request received")]
    RequestReceived = 3,

    [Display(Name = "Request accepted")]
    RequestAccepted = 4,

    [Display(Name = "Request declined")]
    RequestDeclined = 5,

    [Display(Name = "Shift cancelled")]
    ShiftCancelled = 6,

    [Display(Name = "Shift reminder")]
    ShiftReminder = 7,

    [Display(Name = "Shift reopened")]
    ShiftReopened = 8,

    [Display(Name = "Eligibility lost")]
    EligibilityLost = 9,

    [Display(Name = "Business review ready")]
    BusinessReviewReady = 10,

    [Display(Name = "Text reply")]
    [Description("A direct answer to a text the clinician sent. Not a template; the wording is fixed in code.")]
    SmsReply = 11,

    [Display(Name = "Open shift needs attention")]
    [Description("Sent to the agency team when an escalation plan reaches its alert step.")]
    EscalationAlert = 12,

    [Display(Name = "Added to a float pool")]
    [Description("Sent to a clinician a facility added to its own float pool.")]
    FloatPoolAdded = 13,

    [Display(Name = "Instant pay sent")]
    [Description("Sent to a clinician when an advance on their pay has been paid out.")]
    PayAdvancePaid = 14,

    [Display(Name = "Swap needs approval")]
    [Description("Sent to a facility when a clinician has taken over another clinician's shift and the facility has to approve it.")]
    SwapRequested = 15,

    [Display(Name = "Swap decided")]
    [Description("Sent to both clinicians when a shift swap is approved or turned down.")]
    SwapAccepted = 16,

    [Display(Name = "Shift offered by a colleague")]
    [Description("Sent to eligible clinicians when a booked colleague offers their shift.")]
    SwapOffered = 17,

    [Display(Name = "Credential expiring")]
    [Description("Sent to a clinician 30, 14 and 7 days before a credential expires.")]
    CredentialExpiring = 18,

    [Display(Name = "Credential reviewed")]
    [Description("Sent to a clinician when an uploaded credential document is approved or turned down.")]
    CredentialReviewed = 19,

    [Display(Name = "New message about a shift")]
    MessageReceived = 20,

    /// <summary>A shift was worked and its hours wait for the facility to confirm them.</summary>
    [Display(Name = "Sign-off needed")]
    SignOffNeeded = 21,
}
