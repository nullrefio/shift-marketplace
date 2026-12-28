using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Paging.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Models;

[ReadOnly(true)]
public class UnmetRequirementModel : AbstractValidatableModel, IModel
{
    [Required]
    [EnumDataType(typeof(EligibilityRequirementConstants))]
    public EligibilityRequirementConstants Requirement { get; internal set; }

    [Required]
    [MaxLength(ModelMaxLengthValues.UnboundedText)]
    public string Message { get; internal set; } = string.Empty;
}

/// <summary>Whether one clinician can work one shift, and for each requirement whether it is met. Agency staff use it to see why someone was not offered a shift.</summary>
[ReadOnly(true)]
public class EligibilityResultModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ShiftId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    public bool IsEligible { get; internal set; }

    [Required]
    public List<EligibilityRequirementConstants> Met { get; internal set; } = [];

    [Required]
    public List<UnmetRequirementModel> Unmet { get; internal set; } = [];

    public double? DistanceMiles { get; internal set; }
}

/// <summary>A clinician who could work a shift, ranked favourites first, then by reliability.</summary>
[ReadOnly(true)]
public class EligibleClinicianModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(ModelMaxLengthValues.PersonName)]
    public string Name { get; internal set; } = string.Empty;

    [Required]
    public bool IsFavorite { get; internal set; }

    [Required]
    public decimal ReliabilityScore { get; internal set; }

    public double? DistanceMiles { get; internal set; }

    public int? YearsInUnit { get; internal set; }

    /// <summary>
    /// Where the clinician lives (a ZIP centroid), for the "who could work this" map. Agency staff only: a facility user gets null and sees
    /// how many could work the shift, never where they live.
    /// </summary>
    public double? HomeLatitude { get; internal set; }

    public double? HomeLongitude { get; internal set; }
}

/// <summary>Paging for the clinician's "shifts for me" list.</summary>
public class ShiftsForMeFilterModel : ListFilterModel
{
}
