using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Models;

/// <summary>One consent decision in the history.</summary>
[ReadOnly(true)]
public class ConsentEventModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid Id { get; internal set; }

    [Required]
    public bool Granted { get; internal set; }

    [Required, MaxLength(DbEntity.ContactConsent.MaxLengthValues.DisclosureVersion)]
    public string DisclosureVersion { get; internal set; } = string.Empty;

    [Required, MaxLength(DbEntity.ContactConsent.MaxLengthValues.Phone)]
    public string Phone { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(ConsentSourceConstants))]
    public ConsentSourceConstants Source { get; internal set; }

    [Required]
    public DateTime RecordedTimestamp { get; internal set; }
}

/// <summary>A clinician's text-message consent: where it stands now, the wording to agree to, and the history.</summary>
[ReadOnly(true)]
public class SmsConsentModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Phone)]
    public string? Phone { get; internal set; }

    [Required]
    public bool OptedIn { get; internal set; }

    /// <summary>The wording version the clinician last agreed to; null when they never have.</summary>
    [MaxLength(DbEntity.ContactConsent.MaxLengthValues.DisclosureVersion)]
    public string? AgreedVersion { get; internal set; }

    [Required, MaxLength(DbEntity.ContactConsent.MaxLengthValues.DisclosureVersion)]
    public string DisclosureVersion { get; internal set; } = string.Empty;

    [Required, MaxLength(1000)]
    public string DisclosureText { get; internal set; } = string.Empty;

    [Required]
    public List<ConsentEventModel> History { get; internal set; } = [];
}

/// <summary>Turns texts on or off. Turning them on needs a number and the version of the wording the clinician was shown.</summary>
public class SaveSmsConsentModel : IValidatableObject, IModel
{
    [Required]
    public bool OptIn { get; set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Phone)]
    [AutoTrim]
    public string? Phone { get; set; }

    [MaxLength(DbEntity.ContactConsent.MaxLengthValues.DisclosureVersion)]
    [AutoTrim]
    public string? DisclosureVersion { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (!OptIn) yield break;

        if (PhoneNumbers.Normalize(Phone) is null)
            yield return new ValidationResult("Enter a mobile number, for example (212) 555-0124.", [nameof(Phone)]);
        if (string.IsNullOrWhiteSpace(DisclosureVersion))
            yield return new ValidationResult("Agree to the wording to turn texts on.", [nameof(DisclosureVersion)]);
    }
}
