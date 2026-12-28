using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Onboarding.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Onboarding.Models;

/// <summary>One step of the wizard and whether it is done.</summary>
[ReadOnly(true)]
public class OnboardingStepModel : AbstractValidatableModel, IModel
{
    /// <summary>profile, units, availability, texts or credentials.</summary>
    [Required, MaxLength(20)]
    public string Key { get; internal set; } = string.Empty;

    [Required]
    public bool Required { get; internal set; }

    [Required]
    public bool Done { get; internal set; }
}

[ReadOnly(true)]
public class OnboardingModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    /// <summary>Set once the clinician finished the required steps.</summary>
    public DateTime? OnboardedUtc { get; internal set; }

    /// <summary>True when every required step is done, so Complete will succeed.</summary>
    [Required]
    public bool CanComplete { get; internal set; }

    [Required]
    public List<OnboardingStepModel> Steps { get; internal set; } = [];
}

/// <summary>The profile step: how to reach the clinician and where they start from.</summary>
public class SaveOnboardingProfileModel : IValidatableObject, IModel
{
    [Required, MaxLength(DbEntity.Clinician.MaxLengthValues.Phone)]
    [AutoTrim]
    public string Phone { get; set; } = string.Empty;

    [Required, MaxLength(10)]
    [AutoTrim]
    public string HomePostalCode { get; set; } = string.Empty;

    [Required, MaxLength(2)]
    [AutoTrim]
    public string HomeState { get; set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; set; }

    [Range(5, 150)]
    public int TravelRadiusMiles { get; set; } = 25;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Discipline == DisciplineConstants.Unknown)
            yield return new ValidationResult("Choose your discipline.", [nameof(Discipline)]);
        if (!StateCentroids.TryGet(HomeState, out _))
            yield return new ValidationResult("Use a two-letter state, like TX.", [nameof(HomeState)]);
        if (HomePostalCode.Length < 5)
            yield return new ValidationResult("Enter your postal code.", [nameof(HomePostalCode)]);
        if (PhoneNumbers.Normalize(Phone) is null)
            yield return new ValidationResult("Enter a phone number we can text.", [nameof(Phone)]);
    }
}
