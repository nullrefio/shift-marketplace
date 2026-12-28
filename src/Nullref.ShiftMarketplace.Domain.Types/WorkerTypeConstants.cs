namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// How the clinician is engaged. The proof of concept is W-2 only (docs/worker-model.md); <c>Contractor1099</c> exists so the choice is
/// explicit in the data model and is rejected by the clinician service. Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum WorkerTypeConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "W2")]
    [Description("Employee of the agency, per diem.")]
    W2 = 1,

    [Display(Name = "Contractor1099")]
    [Description("Independent contractor. Not supported in the POC.")]
    Contractor1099 = 2,
}
