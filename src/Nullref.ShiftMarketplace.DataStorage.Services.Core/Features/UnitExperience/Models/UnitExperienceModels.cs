using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.UnitExperience.Models;

[ReadOnly(true)]
public class UnitExperienceModel : AbstractValidatableModel, IModel
{
    [Required]
    [EnumDataType(typeof(UnitTypeConstants))]
    public UnitTypeConstants UnitType { get; internal set; }

    [Required]
    public int Years { get; internal set; }
}

public class SaveUnitExperienceModel : IValidatableObject, IModel
{
    [Required]
    [EnumDataType(typeof(UnitTypeConstants))]
    public UnitTypeConstants UnitType { get; set; }

    [Required]
    [Range(0, 60)]
    public int Years { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (UnitType == UnitTypeConstants.Unknown)
            yield return new ValidationResult("Choose a unit type.", [nameof(UnitType)]);
    }
}
