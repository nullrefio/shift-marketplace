using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Models;

/// <summary>A shift one clinician is giving to a colleague.</summary>
[ReadOnly(true)]
public class SwapModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid SwapId { get; internal set; }

    [Required]
    public Guid BookingId { get; internal set; }

    [Required]
    public Guid ShiftId { get; internal set; }

    [Required]
    [EnumDataType(typeof(SwapStatusConstants))]
    public SwapStatusConstants Status { get; internal set; }

    [Required, MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    public string FacilityName { get; internal set; } = string.Empty;

    [Required, MaxLength(DbEntity.FacilityUnit.MaxLengthValues.Name)]
    public string UnitName { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; internal set; }

    [Required]
    public LocalDateTime Start { get; internal set; }

    [Required]
    public LocalDateTime End { get; internal set; }

    [Required, MaxLength(60)]
    public string TimeZoneId { get; internal set; } = string.Empty;

    /// <summary>Who is giving the shift away.</summary>
    [Required, MaxLength(200)]
    public string OfferedBy { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.ShiftSwap.MaxLengthValues.Note)]
    public string? Note { get; internal set; }

    /// <summary>Who took it, once somebody has. Facility staff see it; a clinician sees their own name or the other clinician's.</summary>
    [MaxLength(200)]
    public string? TakenBy { get; internal set; }

    [Required]
    public decimal IncentiveAmount { get; internal set; }

    /// <summary>The pay rate; hidden from callers who may not see it.</summary>
    public decimal? PayRate { get; internal set; }

    /// <summary>True when the facility has to approve the swap before it goes through.</summary>
    [Required]
    public bool NeedsApproval { get; internal set; }

    /// <summary>The caller is the clinician giving it away.</summary>
    [Required]
    public bool IsMine { get; internal set; }

    /// <summary>The caller's own favourite facility.</summary>
    [Required]
    public bool IsFavoriteFacility { get; internal set; }

    public double? DistanceMiles { get; internal set; }

    [Required]
    public DateTime OfferedUtc { get; internal set; }
}

/// <summary>What a clinician sees about swaps: what colleagues offer them, and their own.</summary>
[ReadOnly(true)]
public class SwapBoardModel : AbstractValidatableModel, IModel
{
    /// <summary>Open swaps the clinician could take: their discipline, eligible, not their own, not started.</summary>
    [Required]
    public List<SwapModel> Available { get; internal set; } = [];

    /// <summary>Swaps the clinician offered or took, newest first.</summary>
    [Required]
    public List<SwapModel> Mine { get; internal set; } = [];
}

public class OpenSwapModel : IValidatableObject, IModel
{
    [MaxLength(DbEntity.ShiftSwap.MaxLengthValues.Note)]
    [AutoTrim]
    public string? Note { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
