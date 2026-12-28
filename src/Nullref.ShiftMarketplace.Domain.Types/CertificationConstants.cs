namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// A life-support or specialty certification a shift can require. Also written inside the shift's jsonb requirement list. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum CertificationConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "BLS")]
    [Description("Basic life support.")]
    Bls = 1,

    [Display(Name = "ACLS")]
    [Description("Advanced cardiac life support.")]
    Acls = 2,

    [Display(Name = "PALS")]
    [Description("Pediatric advanced life support.")]
    Pals = 3,

    [Display(Name = "NRP")]
    [Description("Neonatal resuscitation program.")]
    Nrp = 4,

    [Display(Name = "TNCC")]
    [Description("Trauma nursing core course.")]
    Tncc = 5,
}
