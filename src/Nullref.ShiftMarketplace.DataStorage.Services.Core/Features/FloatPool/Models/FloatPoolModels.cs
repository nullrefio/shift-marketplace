using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Models;

/// <summary>A clinician in a facility's float pool, with what they have worked there.</summary>
[ReadOnly(true)]
public class FloatPoolMemberModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required, MaxLength(201)]
    public string Name { get; internal set; } = string.Empty;

    [Required, MaxLength(DbEntity.Clinician.MaxLengthValues.Email)]
    public string Email { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; internal set; }

    /// <summary>The units they usually work; empty means any unit.</summary>
    [Required]
    public List<Guid> HomeUnitIds { get; internal set; } = [];

    [Required]
    public List<string> HomeUnitNames { get; internal set; } = [];

    [Required]
    public LocalDate ActiveFrom { get; internal set; }

    /// <summary>The last day in the pool; null while they are in it.</summary>
    public LocalDate? ActiveTo { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }

    /// <summary>Shifts they completed at this facility as a pool member.</summary>
    [Required]
    public int ShiftsWorked { get; internal set; }

    [Required]
    public decimal HoursWorked { get; internal set; }
}

/// <summary>A facility's float pool: who is in it, how long it is offered shifts first, and the platform fee per hour.</summary>
[ReadOnly(true)]
public class FloatPoolModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid FacilityId { get; internal set; }

    /// <summary>Minutes a new shift is offered to the pool alone, before the agency (when the facility has no escalation plan of its own).</summary>
    [Required]
    public int FirstMinutes { get; internal set; }

    /// <summary>What the platform charges per hour a pool member works. Set by the agency.</summary>
    [Required]
    public decimal FeePerHour { get; internal set; }

    [Required]
    public List<FloatPoolMemberModel> Members { get; internal set; } = [];
}

/// <summary>Adds a clinician the agency already knows, by email, to the pool. They are told by email.</summary>
public class AddFloatPoolMemberModel : IValidatableObject, IModel
{
    [Required, MaxLength(DbEntity.Clinician.MaxLengthValues.Email)]
    [AutoTrim]
    public string Email { get; set; } = string.Empty;

    /// <summary>The units they will usually work. Leave empty for any unit.</summary>
    [Required]
    [MaxLength(50)]
    public List<Guid> HomeUnitIds { get; set; } = [];

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Email))
            yield return new ValidationResult("Enter the clinician's email.", [nameof(Email)]);
    }
}

public class SaveFloatPoolSettingsModel : IValidatableObject, IModel
{
    [Range(0, 24 * 60)]
    public int FirstMinutes { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
