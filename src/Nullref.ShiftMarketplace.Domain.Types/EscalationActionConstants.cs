namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// What one step of a facility's escalation plan does to a shift that is still open. Stored as its underlying
/// <c>int</c>; the values are contractual: append, never renumber or reuse. A plan uses each action at most once.
/// </summary>
public enum EscalationActionConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Offer to favourites")]
    [Description("Offer the shift to the facility's favourite clinicians who are eligible.")]
    Favorites = 1,

    [Display(Name = "Offer to the float pool")]
    [Description("Offer the shift to the facility's float pool.")]
    FloatPool = 2,

    [Display(Name = "Offer to all eligible clinicians")]
    [Description("Offer the shift to every eligible clinician of the agency.")]
    Agency = 3,

    [Display(Name = "Widen the travel radius")]
    [Description("Treat every clinician's travel radius as larger by a percentage for this shift, and offer it to those who now qualify.")]
    WidenRadius = 4,

    [Display(Name = "Add an incentive")]
    [Description("Add a visible incentive line to the shift, up to the plan's limit, and offer it again.")]
    AddIncentive = 5,

    [Display(Name = "Alert the agency team")]
    [Description("Email the scheduler and account managers that the shift is still open.")]
    AlertStaff = 6,
}
