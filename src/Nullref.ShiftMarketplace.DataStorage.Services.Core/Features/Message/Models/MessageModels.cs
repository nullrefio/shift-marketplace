using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Message.Models;

[ReadOnly(true)]
public class MergeFieldModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(40)]
    public string Name { get; internal set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Description { get; internal set; } = string.Empty;

    [Required, MaxLength(300)]
    public string Sample { get; internal set; } = string.Empty;
}

/// <summary>One notification kind on one channel: the wording in use, the built-in wording, and the placeholders it may use.</summary>
[ReadOnly(true)]
public class MessageTemplateModel : AbstractValidatableModel, IModel
{
    [Required]
    [EnumDataType(typeof(NotificationKindConstants))]
    public NotificationKindConstants Kind { get; internal set; }

    [Required]
    [EnumDataType(typeof(NotificationChannelConstants))]
    public NotificationChannelConstants Channel { get; internal set; }

    /// <summary>True when an admin's wording replaces the built-in one.</summary>
    [Required]
    public bool IsCustom { get; internal set; }

    [MaxLength(DbEntity.MessageTemplate.MaxLengthValues.Subject)]
    public string? Subject { get; internal set; }

    [Required, MaxLength(DbEntity.MessageTemplate.MaxLengthValues.BodyText)]
    public string BodyText { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.MessageTemplate.MaxLengthValues.BodyHtml)]
    public string? BodyHtml { get; internal set; }

    [MaxLength(DbEntity.MessageTemplate.MaxLengthValues.Subject)]
    public string? DefaultSubject { get; internal set; }

    [Required, MaxLength(DbEntity.MessageTemplate.MaxLengthValues.BodyText)]
    public string DefaultBodyText { get; internal set; } = string.Empty;

    [Required]
    public List<MergeFieldModel> MergeFields { get; internal set; } = [];
}

/// <summary>What a template looks like with sample values filled in.</summary>
[ReadOnly(true)]
public class MessagePreviewModel : AbstractValidatableModel, IModel
{
    [MaxLength(DbEntity.MessageTemplate.MaxLengthValues.Subject)]
    public string? Subject { get; internal set; }

    [Required, MaxLength(DbEntity.MessageTemplate.MaxLengthValues.BodyText)]
    public string Text { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.BodyHtml)]
    public string? Html { get; internal set; }

    /// <summary>Characters in <see cref="Text"/>; a text message holds 160 in one piece.</summary>
    [Required]
    public int Length { get; internal set; }

    [Required]
    public int Limit { get; internal set; }
}

/// <summary>An admin's wording for one kind on one channel. Placeholders are written <c>{{name}}</c>.</summary>
public class SaveMessageTemplateModel : IValidatableObject, IModel
{
    /// <summary>Email and push headline. Not used for texts.</summary>
    [MaxLength(DbEntity.MessageTemplate.MaxLengthValues.Subject)]
    [AutoTrim]
    public string? Subject { get; set; }

    [Required, MaxLength(DbEntity.MessageTemplate.MaxLengthValues.BodyText)]
    [AutoTrim]
    public string BodyText { get; set; } = string.Empty;

    /// <summary>Email only. Leave empty to use the built-in layout around the text.</summary>
    [MaxLength(DbEntity.MessageTemplate.MaxLengthValues.BodyHtml)]
    public string? BodyHtml { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(BodyText))
            yield return new ValidationResult("Write the message.", [nameof(BodyText)]);
    }
}
