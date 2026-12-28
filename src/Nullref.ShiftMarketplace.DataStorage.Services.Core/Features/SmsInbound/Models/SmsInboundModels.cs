using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SmsInbound.Models;

/// <summary>A text message as an SMS provider posts it to the webhook.</summary>
public class CreateInboundSmsModel : IValidatableObject, IModel
{
    /// <summary>The sender's number.</summary>
    [Required, MaxLength(DbEntity.SmsInbound.MaxLengthValues.Phone)]
    [AutoTrim]
    public string From { get; set; } = string.Empty;

    /// <summary>The number it was sent to (ours).</summary>
    [Required, MaxLength(DbEntity.SmsInbound.MaxLengthValues.Phone)]
    [AutoTrim]
    public string To { get; set; } = string.Empty;

    [MaxLength(DbEntity.SmsInbound.MaxLengthValues.Body)]
    public string Body { get; set; } = string.Empty;

    /// <summary>The provider's id for the message; a message posted twice has the same id.</summary>
    [Required, MaxLength(DbEntity.SmsInbound.MaxLengthValues.ProviderMessageId)]
    [AutoTrim]
    public string MessageId { get; set; } = string.Empty;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(From)) yield return new ValidationResult("The sender's number is required.", [nameof(From)]);
        if (string.IsNullOrWhiteSpace(MessageId)) yield return new ValidationResult("The message id is required.", [nameof(MessageId)]);
    }
}

/// <summary>What we did with an inbound text, and the text we sent back, when we did.</summary>
[ReadOnly(true)]
public class SmsInboundResultModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid Id { get; internal set; }

    [Required, MaxLength(DbEntity.SmsInbound.MaxLengthValues.Keyword)]
    public string Keyword { get; internal set; } = string.Empty;

    [Required, MaxLength(DbEntity.SmsInbound.MaxLengthValues.Outcome)]
    public string Outcome { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.BodyText)]
    public string? Reply { get; internal set; }

    /// <summary>True when the provider had posted this message before; nothing was done a second time.</summary>
    [Required]
    public bool Duplicate { get; internal set; }
}
