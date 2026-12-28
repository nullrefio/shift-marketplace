using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Credential.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Credential.Models;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Credential.Services;

public interface ICredentialService
{
    [QueryMethod]
    Task<List<CredentialModel>> List(Guid clinicianId);
    [CommandMethod]
    Task<CredentialModel> Create(Guid clinicianId, SaveCredentialModel model);
    [CommandMethod]
    Task<CredentialModel> Update(Guid clinicianId, Guid credentialId, SaveCredentialModel model);
    [CommandMethod]
    Task Delete(Guid clinicianId, Guid credentialId);
}

/// <summary>
/// Maintains the Credential Vault stand-in. The marketplace never owns credential truth: once the real integration lands this feature
/// and the table go away. A clinician can see their own credentials but only agency staff change them.
/// </summary>
[ScopedLifetime]
public class CredentialService : ServiceBase, ICredentialService
{
    public CredentialService(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<List<CredentialModel>> List(Guid clinicianId)
    {
        await RequireClinicianAccess(clinicianId, write: false);

        var items = await _context.ClinicianCredentialSnapshot
            .AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId)
            .OrderBy(x => x.CredentialType).ThenBy(x => x.State)
            .ToListAsync();
        return items.Select(x => x.ToModel()).ToList();
    }

    public async Task<CredentialModel> Create(Guid clinicianId, SaveCredentialModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.ClinicianManage);
        await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));

        var entity = new DbEntity.ClinicianCredentialSnapshot { ClinicianId = clinicianId };
        Apply(entity, model);
        _context.AddItem(entity);
        await _context.SaveChangesAsync();
        return entity.ToModel();
    }

    public async Task<CredentialModel> Update(Guid clinicianId, Guid credentialId, SaveCredentialModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.ClinicianManage);

        var entity = await _context.ClinicianCredentialSnapshot
            .FirstOrDefaultAsync(x => x.Id == credentialId && x.ClinicianId == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.ClinicianCredentialSnapshot));
        Apply(entity, model);
        await _context.SaveChangesAsync();
        return entity.ToModel();
    }

    public async Task Delete(Guid clinicianId, Guid credentialId)
    {
        await RequirePermission(PermissionConstants.ClinicianManage);

        var entity = await _context.ClinicianCredentialSnapshot
            .FirstOrDefaultAsync(x => x.Id == credentialId && x.ClinicianId == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.ClinicianCredentialSnapshot));
        _context.DeleteItem(entity);
        await _context.SaveChangesAsync();
    }

    private static void Apply(DbEntity.ClinicianCredentialSnapshot entity, SaveCredentialModel model)
    {
        entity.CredentialType = model.CredentialType;
        entity.Certification = model.Certification;
        entity.Discipline = model.Discipline;
        entity.State = model.State?.ToUpperInvariant();
        entity.ExpiresOn = model.ExpiresOn?.ToDateOnly();
        entity.Status = model.Status;
        entity.SourceNote = model.SourceNote;
    }

}
