using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftMessage.Models;

/// <summary>One message in the thread about a booking.</summary>
[ReadOnly(true)]
public class ShiftMessageModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid MessageId { get; internal set; }

    [Required]
    public Guid BookingId { get; internal set; }

    [Required, MaxLength(DbEntity.ShiftMessage.MaxLengthValues.SenderName)]
    public string SenderName { get; internal set; } = string.Empty;

    /// <summary>Who wrote it, as a role, so the screen can say Clinician, Facility or Agency.</summary>
    [Required]
    [EnumDataType(typeof(UserRoleConstants))]
    public UserRoleConstants SenderRole { get; internal set; }

    /// <summary>True when the caller wrote it.</summary>
    [Required]
    public bool IsMine { get; internal set; }

    [Required, MaxLength(DbEntity.ShiftMessage.MaxLengthValues.Body)]
    public string Body { get; internal set; } = string.Empty;

    [Required]
    public DateTime SentUtc { get; internal set; }
}

public class CreateShiftMessageModel : IValidatableObject, IModel
{
    [Required, MaxLength(DbEntity.ShiftMessage.MaxLengthValues.Body)]
    [AutoTrim]
    public string Body { get; set; } = string.Empty;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Body))
            yield return new ValidationResult("Write a message.", [nameof(Body)]);
    }
}
