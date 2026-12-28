using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FacilityPreference.Models;

/// <summary>A clinician on a facility's favourite list or "do not send" list. <see cref="Reason"/> is set for agency staff only.</summary>
[ReadOnly(true)]
public class FacilityPreferenceModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(201)]
    public string ClinicianName { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.FacilityClinicianBlock.MaxLengthValues.Reason)]
    public string? Reason { get; internal set; }
}

public class AddFacilityBlockModel : IValidatableObject, IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    [MaxLength(DbEntity.FacilityClinicianBlock.MaxLengthValues.Reason)]
    [AutoTrim]
    public string? Reason { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

public class AddFacilityFavoriteModel : IValidatableObject, IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
