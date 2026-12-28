using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Phone.Models;

/// <summary>One text in the thread: what we sent the clinician, or what they sent us.</summary>
[ReadOnly(true)]
public class PhoneTextModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid Id { get; internal set; }

    /// <summary>True when the clinician sent it.</summary>
    [Required]
    public bool FromClinician { get; internal set; }

    [Required, MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.BodyText)]
    public string Body { get; internal set; } = string.Empty;

    [Required]
    public DateTime Timestamp { get; internal set; }
}

[ReadOnly(true)]
public class PhoneEmailModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid Id { get; internal set; }

    [MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.Subject)]
    public string? Subject { get; internal set; }

    [Required, MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.BodyText)]
    public string BodyText { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.BodyHtml)]
    public string? BodyHtml { get; internal set; }

    [Required]
    public DateTime Timestamp { get; internal set; }
}

[ReadOnly(true)]
public class PhonePushModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid Id { get; internal set; }

    [MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.Subject)]
    public string? Title { get; internal set; }

    [Required, MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.BodyText)]
    public string Body { get; internal set; } = string.Empty;

    [Required]
    public DateTime Timestamp { get; internal set; }
}

/// <summary>A clinician whose phone can be opened.</summary>
[ReadOnly(true)]
public class PhoneClinicianModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required, MaxLength(200)]
    public string Name { get; internal set; } = string.Empty;

    [Required, MaxLength(DbEntity.Clinician.MaxLengthValues.Phone)]
    public string Number { get; internal set; } = string.Empty;
}

/// <summary>What a clinician's phone shows right now: the text thread (oldest first), the email inbox and the push notifications (newest first).</summary>
[ReadOnly(true)]
public class PhoneModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required, MaxLength(200)]
    public string Name { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Phone)]
    public string? Number { get; internal set; }

    [Required]
    public bool OptedIn { get; internal set; }

    [Required]
    public List<PhoneTextModel> Texts { get; internal set; } = [];

    [Required]
    public List<PhoneEmailModel> Emails { get; internal set; } = [];

    [Required]
    public List<PhonePushModel> Pushes { get; internal set; } = [];
}

/// <summary>A text typed on the clinician's phone.</summary>
public class CreatePhoneReplyModel : IValidatableObject, IModel
{
    [Required, MaxLength(DbEntity.SmsInbound.MaxLengthValues.Body)]
    [AutoTrim]
    public string Body { get; set; } = string.Empty;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Body))
            yield return new ValidationResult("Type a message.", [nameof(Body)]);
    }
}
