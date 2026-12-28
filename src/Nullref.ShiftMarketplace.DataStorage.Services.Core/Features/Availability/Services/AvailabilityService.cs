using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Availability.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Availability.Models;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Availability.Services;

public interface IAvailabilityService
{
    [QueryMethod]
    Task<List<AvailabilityModel>> List(Guid clinicianId);
    [CommandMethod]
    Task<AvailabilityModel> Create(Guid clinicianId, SaveAvailabilityModel model);
    [CommandMethod]
    Task Delete(Guid clinicianId, Guid availabilityId);
}

/// <summary>
/// A clinician's availability. A clinician with no weekly window is available at any time; with one or more, a shift must fall inside
/// a window. A blackout always wins. Clinicians manage their own; agency staff with <c>ClinicianManage</c> manage anyone's.
/// </summary>
[ScopedLifetime]
public class AvailabilityService : ServiceBase, IAvailabilityService
{
    public AvailabilityService(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<List<AvailabilityModel>> List(Guid clinicianId)
    {
        await RequireClinicianAccess(clinicianId, write: false);
        var zone = await ZoneOf(clinicianId);

        var items = await _context.ClinicianAvailability
            .AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId)
            .OrderBy(x => x.Kind).ThenBy(x => x.DayOfWeek).ThenBy(x => x.StartMinuteOfDay)
            .ToListAsync();
        return items.Select(x => x.ToModel(zone)).ToList();
    }

    public async Task<AvailabilityModel> Create(Guid clinicianId, SaveAvailabilityModel model)
    {
        model.Validate();
        await RequireClinicianAccess(clinicianId, write: true);
        var zone = await ZoneOf(clinicianId);

        var entity = new DbEntity.ClinicianAvailability { ClinicianId = clinicianId, Kind = model.Kind, Note = model.Note };
        if (model.Kind == AvailabilityKindConstants.Weekly)
        {
            entity.DayOfWeek = model.DayOfWeek;
            entity.StartMinuteOfDay = model.StartMinuteOfDay;
            entity.EndMinuteOfDay = model.EndMinuteOfDay;
        }
        else
        {
            entity.BlackoutStartTimestamp = FacilityCalendar.ToInstant(model.BlackoutStart!.Value, zone).ToDateTimeUtc();
            entity.BlackoutEndTimestamp = FacilityCalendar.ToInstant(model.BlackoutEnd!.Value, zone).ToDateTimeUtc();
        }

        _context.AddItem(entity);
        await _context.SaveChangesAsync();
        return entity.ToModel(zone);
    }

    public async Task Delete(Guid clinicianId, Guid availabilityId)
    {
        await RequireClinicianAccess(clinicianId, write: true);

        var entity = await _context.ClinicianAvailability
            .FirstOrDefaultAsync(x => x.Id == availabilityId && x.ClinicianId == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.ClinicianAvailability));
        _context.DeleteItem(entity);
        await _context.SaveChangesAsync();
    }

    private async Task<DateTimeZone> ZoneOf(Guid clinicianId)
    {
        var id = await _context.Clinician.AsNoTracking().Where(x => x.Id == clinicianId).Select(x => x.TimeZoneId).FirstOrDefaultAsync();
        return id is null ? throw new Nullref.Common.ModelBases.Exceptions.EntityNotFoundException(nameof(_context.Clinician)) : DateTimeZoneProviders.Tzdb[id];
    }

}
