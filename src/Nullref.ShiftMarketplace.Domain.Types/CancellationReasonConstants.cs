namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// Why a shift or booking was cancelled. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum CancellationReasonConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Clinician unavailable")]
    ClinicianUnavailable = 1,

    [Display(Name = "Clinician illness")]
    ClinicianIllness = 2,

    [Display(Name = "Facility census low")]
    FacilityCensusLow = 3,

    [Display(Name = "Facility no longer needs it")]
    FacilityNoLongerNeeded = 4,

    [Display(Name = "Other")]
    Other = 5,

    [Display(Name = "Not filled in time")]
    Unfilled = 6,
}
