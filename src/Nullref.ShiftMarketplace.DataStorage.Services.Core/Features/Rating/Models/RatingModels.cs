using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Rating.Models;

[ReadOnly(true)]
public class RatingModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid RatingId { get; internal set; }

    [Required]
    public Guid BookingId { get; internal set; }

    [Required]
    [EnumDataType(typeof(RatedPartyConstants))]
    public RatedPartyConstants RatedParty { get; internal set; }

    [Required]
    public int Stars { get; internal set; }

    [MaxLength(DbEntity.ShiftRating.MaxLengthValues.Note)]
    public string? Note { get; internal set; }
}

public class SaveRatingModel : IValidatableObject, IModel
{
    [Required]
    [Range(1, 5)]
    public int Stars { get; set; }

    [MaxLength(DbEntity.ShiftRating.MaxLengthValues.Note)]
    [AutoTrim]
    public string? Note { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
