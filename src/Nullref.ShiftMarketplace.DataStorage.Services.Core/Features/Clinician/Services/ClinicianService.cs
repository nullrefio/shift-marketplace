using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Clinician.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Clinician.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Clinician.Services;

public interface IClinicianService
{
    [QueryMethod]
    Task<List<ClinicianModel>> List();
    [QueryMethod("Find")]
    Task<ClinicianModel> Get(Guid clinicianId);
    [QueryMethod("GetMe")]
    Task<ClinicianModel> GetOwn();
    [CommandMethod]
    Task<ClinicianModel> Create(SaveClinicianModel model);
    [CommandMethod]
    Task<ClinicianModel> Update(Guid clinicianId, SaveClinicianModel model);
}

/// <summary>
/// Clinicians. Agency staff with <c>ClinicianView</c> see all; a clinician sees only their own record; facility users see none (they
/// meet a clinician only through a shift request). Writes need <c>ClinicianManage</c>. Clinicians are deactivated, never deleted.
/// </summary>
[ScopedLifetime]
public class ClinicianService : ServiceBase, IClinicianService
{
    public ClinicianService(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<List<ClinicianModel>> List()
    {
        await RequirePermission(PermissionConstants.ClinicianView);

        var items = await _context.Clinician.AsNoTracking().OrderBy(x => x.LastName).ThenBy(x => x.FirstName).ToListAsync();
        return items.Select(x => x.ToModel()).ToList();
    }

    public async Task<ClinicianModel> Get(Guid clinicianId)
    {
        await RequireClinicianAccess(clinicianId, write: false);

        var entity = await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));
        return entity.ToModel();
    }

    public async Task<ClinicianModel> GetOwn()
    {
        var id = await GetCallerClinicianId() ?? throw new ForbiddenException();
        var entity = await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id).ThrowIfNotFoundAsync(nameof(_context.Clinician));
        return entity.ToModel();
    }

    public async Task<ClinicianModel> Create(SaveClinicianModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.ClinicianManage);
        await EnsureAccountCanBeLinked(model.AppUserId, null);

        var entity = new DbEntity.Clinician();
        entity.Apply(model);
        _context.AddItem(entity);
        await _context.SaveChangesAsync();
        return entity.ToModel();
    }

    public async Task<ClinicianModel> Update(Guid clinicianId, SaveClinicianModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.ClinicianManage);

        var entity = await _context.Clinician.FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));
        await EnsureAccountCanBeLinked(model.AppUserId, clinicianId);

        entity.Apply(model);
        await _context.SaveChangesAsync();
        return entity.ToModel();
    }

    private async Task EnsureAccountCanBeLinked(Guid? appUserId, Guid? clinicianId)
    {
        if (appUserId is null)
            return;

        var user = await _context.AppUser.AsNoTracking().FirstOrDefaultAsync(x => x.Id == appUserId).ThrowIfNotFoundAsync(nameof(_context.AppUser));
        if (user.Role != UserRoleConstants.Clinician)
            throw new RequestValidationException(nameof(SaveClinicianModel.AppUserId), "The account does not have the Clinician role.");

        await _context.Clinician.AnyAsync(x => x.AppUserId == appUserId && x.Id != clinicianId).ThrowIfExistsAsync(nameof(_context.Clinician));
    }
}
