namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// The requirements the eligibility engine checks (decision D5). A failed one is reported to agency staff as the reason a
/// clinician was not offered a shift. Stored nowhere. Appended to, never renumbered.
/// </summary>
public enum EligibilityRequirementConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Clinician active")]
    ClinicianActive = 1,

    [Display(Name = "Discipline")]
    Discipline = 2,

    [Display(Name = "Unit experience")]
    UnitExperience = 3,

    [Display(Name = "License")]
    License = 4,

    [Display(Name = "Certification")]
    Certification = 5,

    [Display(Name = "Exclusion check")]
    Exclusion = 6,

    [Display(Name = "Blocked by facility")]
    Blocked = 7,

    [Display(Name = "Overlapping booking")]
    Overlap = 8,

    [Display(Name = "Travel radius")]
    Distance = 9,

    [Display(Name = "Availability")]
    Availability = 10,
}
