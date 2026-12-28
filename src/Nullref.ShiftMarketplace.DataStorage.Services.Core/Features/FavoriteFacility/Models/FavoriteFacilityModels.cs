using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FavoriteFacility.Models;

/// <summary>A facility the clinician can work at, and whether they have starred it.</summary>
[ReadOnly(true)]
public class FavoriteFacilityModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid FacilityId { get; internal set; }

    [Required, MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    public string Name { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.Facility.MaxLengthValues.City)]
    public string? City { get; internal set; }

    [MaxLength(2)]
    public string? State { get; internal set; }

    [Required]
    public bool IsFavorite { get; internal set; }

    /// <summary>Shifts at the facility that are open now.</summary>
    [Required]
    public int OpenShifts { get; internal set; }

    /// <summary>Shifts the clinician has completed there.</summary>
    [Required]
    public int ShiftsWorked { get; internal set; }
}

public class AddFavoriteFacilityModel : IValidatableObject, IModel
{
    [Required]
    public Guid FacilityId { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
        => FacilityId == Guid.Empty ? [new ValidationResult("Choose a facility.", [nameof(FacilityId)])] : [];
}
