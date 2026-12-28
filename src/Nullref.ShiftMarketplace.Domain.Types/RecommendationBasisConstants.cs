namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// Where a recommended incentive came from. Stored nowhere; sent to the posting page. The values are contractual: append, never renumber or reuse.
/// </summary>
public enum RecommendationBasisConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "This facility's own shifts")]
    Facility = 1,

    [Display(Name = "All facilities")]
    Agency = 2,

    [Display(Name = "The rate card")]
    RateCard = 3,
}
