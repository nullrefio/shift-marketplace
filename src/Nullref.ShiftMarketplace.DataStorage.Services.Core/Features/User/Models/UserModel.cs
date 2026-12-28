using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Models;

[ReadOnly(true)]
public class UserModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid UserId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.AppUser.MaxLengthValues.Email)]
    public string Email { get; internal set; } = string.Empty;

    [Required]
    [MaxLength(DbEntity.AppUser.MaxLengthValues.DisplayName)]
    public string DisplayName { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(UserRoleConstants))]
    public UserRoleConstants Role { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? LastLoginUtc { get; internal set; }

    /// <summary>Set for a facility-role account: the one facility it works for.</summary>
    public Guid? FacilityId { get; internal set; }
}

public class CreateUserModel : IValidatableObject, IModel
{
    [Required]
    [EmailAddress]
    [MaxLength(DbEntity.AppUser.MaxLengthValues.Email)]
    [AutoTrim]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(DbEntity.AppUser.MaxLengthValues.DisplayName)]
    [AutoTrim]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(UserRoleConstants))]
    public UserRoleConstants Role { get; set; }

    /// <summary>The initial password; the user can change it after signing in.</summary>
    [Required]
    [MaxLength(PasswordPolicy.MaximumLength)]
    public string Password { get; set; } = string.Empty;

    /// <summary>Required for a facility manager or facility scheduler: the facility the account is scoped to. Ignored for other roles.</summary>
    public Guid? FacilityId { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Role == UserRoleConstants.Unknown)
            yield return new ValidationResult("Choose a role.", [nameof(Role)]);

        if (RolePermissions.IsFacilityUser(Role) && (FacilityId is null || FacilityId == Guid.Empty))
            yield return new ValidationResult("Choose the facility this account works for.", [nameof(FacilityId)]);

        var problem = PasswordPolicy.Validate(Password);
        if (problem is not null)
            yield return new ValidationResult(problem, [nameof(Password)]);
    }
}

public class UpdateUserModel : IValidatableObject, IModel
{
    [Required]
    [MaxLength(DbEntity.AppUser.MaxLengthValues.DisplayName)]
    [AutoTrim]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(UserRoleConstants))]
    public UserRoleConstants Role { get; set; }

    [Required]
    public bool IsActive { get; set; } = true;

    /// <summary>Set to replace the password (an Admin reset). Leave null to keep it.</summary>
    [MaxLength(PasswordPolicy.MaximumLength)]
    public string? NewPassword { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Role == UserRoleConstants.Unknown)
            yield return new ValidationResult("Choose a role.", [nameof(Role)]);

        if (NewPassword is not null)
        {
            var problem = PasswordPolicy.Validate(NewPassword);
            if (problem is not null)
                yield return new ValidationResult(problem, [nameof(NewPassword)]);
        }
    }
}
