namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// The kind of unit a shift is on. Drives default certifications and the experience a clinician needs. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum UnitTypeConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Med-Surg")]
    MedSurg = 1,

    [Display(Name = "ICU")]
    Icu = 2,

    [Display(Name = "ER")]
    Er = 3,

    [Display(Name = "Pediatrics")]
    Pediatrics = 4,

    [Display(Name = "NICU")]
    Nicu = 5,

    [Display(Name = "Labor and delivery")]
    LaborAndDelivery = 6,

    [Display(Name = "Telemetry")]
    Telemetry = 7,

    [Display(Name = "OR / PACU")]
    OrPacu = 8,

    [Display(Name = "Rehab")]
    Rehab = 9,
}
