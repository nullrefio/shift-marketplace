namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>The short code in a text message's link (<c>/s/:code</c>) and the shift it opens. One per shift, created when first needed.</summary>
public class ShortLink : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Code = 12;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, MaxLength(MaxLengthValues.Code)]
    [Indexed(isUnique: true)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [Indexed(isUnique: true)]
    public Guid ShiftId { get; set; }

    public virtual Shift? Shift { get; set; }
}
