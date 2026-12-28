namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// The discipline a clinician works and a shift needs. A closed set the eligibility engine switches on, so an enum rather than a lookup
/// table (recorded as a deviation in src/AGENTS.md). Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum DisciplineConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Registered nurse")]
    RegisteredNurse = 1,

    [Display(Name = "Licensed practical nurse")]
    LicensedPracticalNurse = 2,

    [Display(Name = "Respiratory therapist")]
    RespiratoryTherapist = 3,

    [Display(Name = "Physical therapist")]
    PhysicalTherapist = 4,
}
