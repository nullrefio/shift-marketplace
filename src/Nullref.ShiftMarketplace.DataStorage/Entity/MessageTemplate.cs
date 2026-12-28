namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// An admin's replacement for the built-in wording of one notification kind on one channel. No row means the built-in text is used.
/// Merge fields are written <c>{{name}}</c>.
/// </summary>
public class MessageTemplate : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Subject = 300;
        public const int BodyText = 2000;
        public const int BodyHtml = 10000;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, EnumConstraint(typeof(NotificationKindConstants))]
    [Indexed(name: "MessageTemplateKindChannel", columnIndex: 0, isUnique: true)]
    public NotificationKindConstants Kind { get; set; }

    [Required, EnumConstraint(typeof(NotificationChannelConstants))]
    [Indexed(name: "MessageTemplateKindChannel", columnIndex: 1, isUnique: true)]
    public NotificationChannelConstants Channel { get; set; }

    /// <summary>Email only.</summary>
    [MaxLength(MaxLengthValues.Subject)]
    public string? Subject { get; set; }

    [Required, MaxLength(MaxLengthValues.BodyText)]
    public string BodyText { get; set; } = string.Empty;

    /// <summary>Email only. Null means the email's HTML is the built-in layout around <see cref="BodyText"/>.</summary>
    [MaxLength(MaxLengthValues.BodyHtml)]
    public string? BodyHtml { get; set; }

    public Guid? UpdatedByUserId { get; set; }
}
