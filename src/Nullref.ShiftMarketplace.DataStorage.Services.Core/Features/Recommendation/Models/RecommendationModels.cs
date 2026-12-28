using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Recommendation.Models;

/// <summary>The shift about to be posted. Only what the history is matched on: the discipline, the type of shift (from its start time) and how far ahead it is posted.</summary>
public class RecommendationFilterModel : IValidatableObject, IModel
{
    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime Start { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

/// <summary>An incentive for a shift about to be posted, and the evidence for it. The base rate is never changed (D8): this is only the visible incentive line.</summary>
[ReadOnly(true)]
public class RecommendationModel : AbstractValidatableModel, IModel
{
    /// <summary>Dollars on the shift; zero when no incentive is needed or there is no basis to suggest one.</summary>
    [Required]
    public decimal IncentiveAmount { get; internal set; }

    [Required]
    [EnumDataType(typeof(RecommendationBasisConstants))]
    public RecommendationBasisConstants Basis { get; internal set; }

    /// <summary>Similar settled shifts the figures come from.</summary>
    [Required]
    public int SampleSize { get; internal set; }

    /// <summary>Fill rate of similar shifts that had this incentive (a nearby amount); null when the recommendation is none.</summary>
    public decimal? FillRateWithPercent { get; internal set; }

    [Required]
    public int WithSampleSize { get; internal set; }

    /// <summary>Fill rate of similar shifts with no incentive; null when too few to say.</summary>
    public decimal? FillRateWithoutPercent { get; internal set; }

    [Required]
    public int WithoutSampleSize { get; internal set; }

    /// <summary>True when the expected fill rate reaches the 85% target; false when it is the best that history shows.</summary>
    [Required]
    public bool MeetsTarget { get; internal set; }

    /// <summary>The whole recommendation in a sentence, with where it comes from.</summary>
    [Required]
    [MaxLength(500)]
    public string Summary { get; internal set; } = string.Empty;
}
