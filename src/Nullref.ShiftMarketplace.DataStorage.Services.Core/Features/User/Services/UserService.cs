using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Utilities;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Services;

public interface IUserService
{
    [QueryMethod]
    Task<List<UserModel>> List();
    [CommandMethod]
    Task<UserModel> Create(CreateUserModel model);
    [CommandMethod]
    Task<UserModel> Update(Guid userId, UpdateUserModel model);
}

/// <summary>
/// Account administration (<c>UserView</c> / <c>UserManage</c>, Admin only). There is no delete: a
/// disabled account stays so that everything it posted, claimed or booked stays attributed. A facility-role
/// account is created together with its <c>facility_user</c> link; a clinician account is linked from the
/// clinician side (<c>Clinician.AppUserId</c>), by the clinician feature.
/// </summary>
/// <remarks>
/// An Admin cannot disable or demote their own account, so the system cannot be left without one.
/// </remarks>
[ScopedLifetime]
public class UserService : ServiceBase, IUserService
{
    public UserService(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<List<UserModel>> List()
    {
        await RequirePermission(PermissionConstants.UserView);

        var items = await _context.AppUser
            .AsNoTracking()
            .OrderBy(x => x.DisplayName)
            .ToListAsync();

        var facilityByUser = await _context.FacilityUser
            .AsNoTracking()
            .ToDictionaryAsync(x => x.AppUserId, x => x.FacilityId);

        return items.Select(x => x.ToModel(facilityByUser.TryGetValue(x.Id, out var facilityId) ? facilityId : null)).ToList();
    }

    public async Task<UserModel> Create(CreateUserModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.UserManage);

        await _context.AppUser.AnyAsync(x => x.Email == model.Email).ThrowIfExistsAsync(nameof(_context.AppUser));

        Guid? facilityId = null;
        if (RolePermissions.IsFacilityUser(model.Role))
        {
            facilityId = model.FacilityId;
            if (!await _context.Facility.AnyAsync(x => x.Id == facilityId))
                throw new RequestValidationException(nameof(model.FacilityId), "That facility does not exist.");
        }

        var entity = new DbEntity.AppUser
        {
            Email = model.Email,
            DisplayName = model.DisplayName,
            Role = model.Role,
            PasswordHash = PasswordHasher.Hash(model.Password),
        };

        _context.AddItem(entity);

        if (facilityId is not null)
            _context.AddItem(new DbEntity.FacilityUser { AppUserId = entity.Id, FacilityId = facilityId.Value });

        // One SaveChanges: the account and its facility link are created together or not at all.
        await _context.SaveChangesAsync();

        return entity.ToModel(facilityId);
    }

    public async Task<UserModel> Update(Guid userId, UpdateUserModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.UserManage);

        var entity = await _context.AppUser
            .FirstOrDefaultAsync(x => x.Id == userId)
            .ThrowIfNotFoundAsync(nameof(_context.AppUser));

        if (entity.Id == caller.Id && (!model.IsActive || model.Role != caller.Role))
            throw new RequestValidationException(nameof(model.Role), "You cannot disable or change the role of your own account.");

        entity.DisplayName = model.DisplayName;
        entity.Role = model.Role;
        entity.IsActive = model.IsActive;
        if (model.NewPassword is not null)
            entity.PasswordHash = PasswordHasher.Hash(model.NewPassword);

        await _context.SaveChangesAsync();

        var facilityId = await _context.FacilityUser
            .AsNoTracking()
            .Where(x => x.AppUserId == entity.Id)
            .Select(x => (Guid?)x.FacilityId)
            .FirstOrDefaultAsync();

        return entity.ToModel(facilityId);
    }

}
