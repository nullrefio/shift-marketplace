namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// How an analytics report is cut. Not every endpoint takes every cut (reliability is by facility or clinician, the offer funnel by
/// facility, discipline or channel). Stored nowhere; the values are part of the API, so append, never renumber or reuse.
/// </summary>
public enum AnalyticsGroupByConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Month")]
    Month = 1,

    [Display(Name = "Facility")]
    Facility = 2,

    [Display(Name = "Discipline")]
    Discipline = 3,

    [Display(Name = "Unit type")]
    UnitType = 4,

    [Display(Name = "Shift type")]
    ShiftType = 5,

    [Display(Name = "Lead time")]
    LeadTime = 6,

    [Display(Name = "Clinician")]
    Clinician = 7,

    [Display(Name = "Channel")]
    Channel = 8,
}

/// <summary>How far ahead a shift was posted: start minus posted time.</summary>
public enum LeadTimeBucketConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Under 24 hours")]
    UnderOneDay = 1,

    [Display(Name = "1 to 3 days")]
    OneToThreeDays = 2,

    [Display(Name = "3 to 7 days")]
    ThreeToSevenDays = 3,

    [Display(Name = "Over 7 days")]
    OverSevenDays = 4,
}
