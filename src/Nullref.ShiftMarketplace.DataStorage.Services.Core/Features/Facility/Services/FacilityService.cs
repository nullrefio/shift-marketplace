using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Services;

public interface IFacilityService
{
    [QueryMethod]
    Task<List<FacilityModel>> List();
    [QueryMethod("Find")]
    Task<FacilityModel> Get(Guid facilityId);
    [CommandMethod]
    Task<FacilityModel> Create(SaveFacilityModel model);
    [CommandMethod]
    Task<FacilityModel> Update(Guid facilityId, SaveFacilityModel model);
    [QueryMethod]
    Task<List<FacilityUnitModel>> ListUnits(Guid facilityId);
    [CommandMethod]
    Task<FacilityUnitModel> AddUnit(Guid facilityId, SaveFacilityUnitModel model);
    [CommandMethod]
    Task<FacilityUnitModel> UpdateUnit(Guid facilityId, Guid facilityUnitId, SaveFacilityUnitModel model);
}

/// <summary>
/// Facilities and their units. Reads: agency staff see every facility, a facility user only their own (anything else is a 404, so the
/// endpoint does not confirm which facilities exist), a clinician none. Writes need <c>FacilityManage</c> (agency account managers).
/// Facilities and units are deactivated, never deleted: shifts point at them.
/// </summary>
[ScopedLifetime]
public class FacilityService : ServiceBase, IFacilityService
{
    public FacilityService(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<List<FacilityModel>> List()
    {
        var query = await VisibleFacilities();
        var items = await query.OrderBy(x => x.Name).ToListAsync();
        return items.Select(x => x.ToModel()).ToList();
    }

    public async Task<FacilityModel> Get(Guid facilityId)
        => (await GetVisibleFacility(facilityId)).ToModel();

    public async Task<FacilityModel> Create(SaveFacilityModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.FacilityManage);

        var entity = new DbEntity.Facility();
        entity.Apply(model);
        _context.AddItem(entity);
        await _context.SaveChangesAsync();
        return entity.ToModel();
    }

    public async Task<FacilityModel> Update(Guid facilityId, SaveFacilityModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.FacilityManage);

        // Changing the zone re-files nothing: a shift keeps the zone it was posted in (decision D7).
        var entity = await _context.Facility.FirstOrDefaultAsync(x => x.Id == facilityId).ThrowIfNotFoundAsync(nameof(_context.Facility));
        entity.Apply(model);
        await _context.SaveChangesAsync();
        return entity.ToModel();
    }

    public async Task<List<FacilityUnitModel>> ListUnits(Guid facilityId)
    {
        await GetVisibleFacility(facilityId);

        var items = await _context.FacilityUnit
            .AsNoTracking()
            .Where(x => x.FacilityId == facilityId)
            .OrderBy(x => x.Name)
            .ToListAsync();
        return items.Select(x => x.ToModel()).ToList();
    }

    public async Task<FacilityUnitModel> AddUnit(Guid facilityId, SaveFacilityUnitModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.FacilityManage);
        await _context.Facility.AsNoTracking().FirstOrDefaultAsync(x => x.Id == facilityId).ThrowIfNotFoundAsync(nameof(_context.Facility));

        await _context.FacilityUnit.AnyAsync(x => x.FacilityId == facilityId && x.Name == model.Name).ThrowIfExistsAsync(nameof(_context.FacilityUnit));

        var entity = new DbEntity.FacilityUnit { FacilityId = facilityId, Name = model.Name, UnitType = model.UnitType, IsActive = model.IsActive };
        Arrival(entity, model);
        _context.AddItem(entity);
        await _context.SaveChangesAsync();
        return entity.ToModel();
    }

    public async Task<FacilityUnitModel> UpdateUnit(Guid facilityId, Guid facilityUnitId, SaveFacilityUnitModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.FacilityManage);

        var entity = await _context.FacilityUnit
            .FirstOrDefaultAsync(x => x.Id == facilityUnitId && x.FacilityId == facilityId)
            .ThrowIfNotFoundAsync(nameof(_context.FacilityUnit));

        await _context.FacilityUnit.AnyAsync(x => x.FacilityId == facilityId && x.Name == model.Name && x.Id != facilityUnitId).ThrowIfExistsAsync(nameof(_context.FacilityUnit));

        entity.Name = model.Name;
        entity.UnitType = model.UnitType;
        entity.IsActive = model.IsActive;
        Arrival(entity, model);
        await _context.SaveChangesAsync();
        return entity.ToModel();
    }

    private static void Arrival(DbEntity.FacilityUnit entity, SaveFacilityUnitModel model)
    {
        static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
        entity.ArrivalInstructions = Blank(model.ArrivalInstructions);
        entity.ParkingNotes = Blank(model.ParkingNotes);
        entity.ReportToName = Blank(model.ReportToName);
        entity.ReportToPhone = Blank(model.ReportToPhone);
    }
}
