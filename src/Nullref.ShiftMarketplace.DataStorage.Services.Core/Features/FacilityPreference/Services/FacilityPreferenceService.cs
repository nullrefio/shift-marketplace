using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FacilityPreference.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FacilityPreference.Services;

public interface IFacilityPreferenceService
{
    [QueryMethod]
    Task<List<FacilityPreferenceModel>> ListFavorites(Guid facilityId);
    [CommandMethod]
    Task<List<FacilityPreferenceModel>> AddFavorite(Guid facilityId, AddFacilityFavoriteModel model);
    [CommandMethod]
    Task RemoveFavorite(Guid facilityId, Guid clinicianId);
    [QueryMethod]
    Task<List<FacilityPreferenceModel>> ListBlocks(Guid facilityId);
    [CommandMethod]
    Task<List<FacilityPreferenceModel>> AddBlock(Guid facilityId, AddFacilityBlockModel model);
    [CommandMethod]
    Task RemoveBlock(Guid facilityId, Guid clinicianId);
}

/// <summary>
/// A facility's favourite clinicians (notified and ranked first) and its "do not send" list (never offered, never ranked). A facility
/// user manages only their own facility's lists; the block reason is visible to agency staff only.
/// </summary>
[ScopedLifetime]
public class FacilityPreferenceService : ServiceBase, IFacilityPreferenceService
{
    public FacilityPreferenceService(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<List<FacilityPreferenceModel>> ListFavorites(Guid facilityId)
    {
        await RequirePermission(PermissionConstants.FavoriteManage);
        await GetVisibleFacility(facilityId);

        var items = await _context.FacilityFavorite
            .AsNoTracking()
            .Where(x => x.FacilityId == facilityId)
            .Select(x => new { x.ClinicianId, x.Clinician.FirstName, x.Clinician.LastName })
            .ToListAsync();
        return items.OrderBy(x => x.LastName).Select(x => new FacilityPreferenceModel { ClinicianId = x.ClinicianId, ClinicianName = $"{x.FirstName} {x.LastName}" }).ToList();
    }

    public async Task<List<FacilityPreferenceModel>> AddFavorite(Guid facilityId, AddFacilityFavoriteModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.FavoriteManage);
        await GetVisibleFacility(facilityId);
        await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == model.ClinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));

        if (!await _context.FacilityFavorite.AnyAsync(x => x.FacilityId == facilityId && x.ClinicianId == model.ClinicianId))
        {
            _context.AddItem(new DbEntity.FacilityFavorite { FacilityId = facilityId, ClinicianId = model.ClinicianId });
            await _context.SaveChangesAsync();
        }

        return await ListFavorites(facilityId);
    }

    public async Task RemoveFavorite(Guid facilityId, Guid clinicianId)
    {
        await RequirePermission(PermissionConstants.FavoriteManage);
        await GetVisibleFacility(facilityId);

        var entity = await _context.FacilityFavorite
            .FirstOrDefaultAsync(x => x.FacilityId == facilityId && x.ClinicianId == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.FacilityFavorite));
        _context.DeleteItem(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<List<FacilityPreferenceModel>> ListBlocks(Guid facilityId)
    {
        var caller = await RequirePermission(PermissionConstants.FavoriteManage);
        await GetVisibleFacility(facilityId);
        var seesReason = RolePermissions.IsStaff(caller.Role);

        var items = await _context.FacilityClinicianBlock
            .AsNoTracking()
            .Where(x => x.FacilityId == facilityId)
            .Select(x => new { x.ClinicianId, x.Clinician.FirstName, x.Clinician.LastName, x.Reason })
            .ToListAsync();
        return items.OrderBy(x => x.LastName)
            .Select(x => new FacilityPreferenceModel { ClinicianId = x.ClinicianId, ClinicianName = $"{x.FirstName} {x.LastName}", Reason = seesReason ? x.Reason : null })
            .ToList();
    }

    public async Task<List<FacilityPreferenceModel>> AddBlock(Guid facilityId, AddFacilityBlockModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.FavoriteManage);
        await GetVisibleFacility(facilityId);
        await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == model.ClinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));

        var existing = await _context.FacilityClinicianBlock.FirstOrDefaultAsync(x => x.FacilityId == facilityId && x.ClinicianId == model.ClinicianId);
        if (existing is null)
            _context.AddItem(new DbEntity.FacilityClinicianBlock { FacilityId = facilityId, ClinicianId = model.ClinicianId, Reason = model.Reason });
        else
            existing.Reason = model.Reason;

        // A blocked clinician cannot also be a favourite.
        var favorite = await _context.FacilityFavorite.FirstOrDefaultAsync(x => x.FacilityId == facilityId && x.ClinicianId == model.ClinicianId);
        if (favorite is not null)
            _context.DeleteItem(favorite);

        await _context.SaveChangesAsync();
        return await ListBlocks(facilityId);
    }

    public async Task RemoveBlock(Guid facilityId, Guid clinicianId)
    {
        await RequirePermission(PermissionConstants.FavoriteManage);
        await GetVisibleFacility(facilityId);

        var entity = await _context.FacilityClinicianBlock
            .FirstOrDefaultAsync(x => x.FacilityId == facilityId && x.ClinicianId == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.FacilityClinicianBlock));
        _context.DeleteItem(entity);
        await _context.SaveChangesAsync();
    }
}
