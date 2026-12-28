using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.UnitExperience.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.UnitExperience.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.UnitExperience.Services;

public interface IUnitExperienceService
{
    [QueryMethod]
    Task<List<UnitExperienceModel>> List(Guid clinicianId);
    [CommandMethod]
    Task<List<UnitExperienceModel>> Upsert(Guid clinicianId, SaveUnitExperienceModel model);
    [CommandMethod]
    Task Delete(Guid clinicianId, UnitTypeConstants unitType);
}

/// <summary>Years a clinician has worked in each unit type; the eligibility engine compares it to a shift's minimum experience.</summary>
[ScopedLifetime]
public class UnitExperienceService : ServiceBase, IUnitExperienceService
{
    public UnitExperienceService(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<List<UnitExperienceModel>> List(Guid clinicianId)
    {
        await RequireClinicianAccess(clinicianId, write: false);

        var items = await _context.ClinicianUnitExperience
            .AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId)
            .OrderBy(x => x.UnitType)
            .ToListAsync();
        return items.Select(x => x.ToModel()).ToList();
    }

    public async Task<List<UnitExperienceModel>> Upsert(Guid clinicianId, SaveUnitExperienceModel model)
    {
        model.Validate();
        await RequireClinicianAccess(clinicianId, write: true);
        await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));

        var entity = await _context.ClinicianUnitExperience.FirstOrDefaultAsync(x => x.ClinicianId == clinicianId && x.UnitType == model.UnitType);
        if (entity is null)
            _context.AddItem(new DbEntity.ClinicianUnitExperience { ClinicianId = clinicianId, UnitType = model.UnitType, Years = model.Years });
        else
            entity.Years = model.Years;

        await _context.SaveChangesAsync();
        return await List(clinicianId);
    }

    public async Task Delete(Guid clinicianId, UnitTypeConstants unitType)
    {
        await RequireClinicianAccess(clinicianId, write: true);

        var entity = await _context.ClinicianUnitExperience
            .FirstOrDefaultAsync(x => x.ClinicianId == clinicianId && x.UnitType == unitType)
            .ThrowIfNotFoundAsync(nameof(_context.ClinicianUnitExperience));
        _context.DeleteItem(entity);
        await _context.SaveChangesAsync();
    }
}
