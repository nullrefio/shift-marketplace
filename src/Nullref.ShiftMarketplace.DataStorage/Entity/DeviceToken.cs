namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A push token for a signed-in user's device (the locumtenens DeviceToken pattern, decision D10).
/// </summary>
public class DeviceToken : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Token = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public Guid AppUserId { get; set; }

    [Required, MaxLength(MaxLengthValues.Token)]
    [Indexed(name: "DeviceTokenToken", columnIndex: 0, isUnique: true)]
    public string Token { get; set; } = string.Empty;

    [Required, EnumConstraint(typeof(DevicePlatformConstants))]
    public DevicePlatformConstants Platform { get; set; }

    [Required]
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual AppUser AppUser { get; set; }
}
