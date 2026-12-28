namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A sign-in account: agency staff, a facility user or a clinician. The role decides the permissions (see RolePermissions); a clinician or facility-user row is linked to the account from the other side.
/// </summary>
public class AppUser : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Email = 254;
        public const int PasswordHash = 300;
        public const int DisplayName = 200;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    /// <summary>Sign-in name. Unique (case-insensitive by collation).</summary>
    [Required, MaxLength(MaxLengthValues.Email)]
    [Indexed(name: "AppUserEmail", columnIndex: 0, isUnique: true)]
    public string Email { get; set; } = string.Empty;

    /// <summary>PBKDF2 hash, iterations.salt.hash. Never leaves the service layer.</summary>
    [Required, MaxLength(MaxLengthValues.PasswordHash)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.DisplayName)]
    public string DisplayName { get; set; } = string.Empty;

    [Required, EnumConstraint(typeof(UserRoleConstants))]
    public UserRoleConstants Role { get; set; } = UserRoleConstants.Unknown;

    /// <summary>Disabled, not deleted: everything the account touched stays attributed to it.</summary>
    [Required]
    [Indexed]
    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginTimestamp { get; set; }

    // Navigation properties
}
