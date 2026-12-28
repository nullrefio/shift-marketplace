namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// Where one shift's pay stands for the clinician (step 35). Computed, never stored. The values are contractual: append, never renumber or reuse.
/// </summary>
public enum EarningStatusConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Booked")]
    [Description("Not worked yet.")]
    Booked = 1,

    [Display(Name = "Worked")]
    [Description("Worked; the facility has not signed off the hours.")]
    Worked = 2,

    [Display(Name = "Signed off")]
    [Description("The facility confirmed the hours. Part of the pay can be taken now.")]
    SignedOff = 3,

    [Display(Name = "Advanced")]
    [Description("Part of the pay has been taken early; the rest arrives with the regular payroll.")]
    Advanced = 4,

    [Display(Name = "Paid")]
    [Description("Paid in the regular payroll.")]
    Paid = 5,
}
