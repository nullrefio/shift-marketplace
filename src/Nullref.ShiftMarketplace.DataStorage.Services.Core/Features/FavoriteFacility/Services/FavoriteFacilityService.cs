using Microsoft.EntityFrameworkCore;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FavoriteFacility.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FavoriteFacility.Services;

public interface IFavoriteFacilityService
{
    [QueryMethod]
    Task<List<FavoriteFacilityModel>> List(Guid clinicianId);
    [CommandMethod]
    Task<List<FavoriteFacilityModel>> Add(Guid clinicianId, AddFavoriteFacilityModel model);
    [CommandMethod]
    Task<List<FavoriteFacilityModel>> Remove(Guid clinicianId, Guid facilityId);
}

/// <summary>
/// The facilities a clinician has starred. Starred facilities rank first in "shifts for me" (after the ones that favour the
/// clinician) and the clinician is offered their shifts sooner (after the facility's own favourites). A clinician changes only their own list.
/// </summary>
[ScopedLifetime]
public class FavoriteFacilityService : ServiceBase, IFavoriteFacilityService
{
    public FavoriteFacilityService(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<List<FavoriteFacilityModel>> List(Guid clinicianId)
    {
        await RequireClinicianAccess(clinicianId, write: false);
        return await Load(clinicianId);
    }

    public async Task<List<FavoriteFacilityModel>> Add(Guid clinicianId, AddFavoriteFacilityModel model)
    {
        model.Validate();
        await RequireClinicianAccess(clinicianId, write: true);
        await _context.Facility.AsNoTracking().FirstOrDefaultAsync(x => x.Id == model.FacilityId && x.IsActive).ThrowIfNotFoundAsync(nameof(_context.Facility));

        if (!await _context.ClinicianFavoriteFacility.AnyAsync(x => x.ClinicianId == clinicianId && x.FacilityId == model.FacilityId))
        {
            _context.AddItem(new DbEntity.ClinicianFavoriteFacility { ClinicianId = clinicianId, FacilityId = model.FacilityId });
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // A second press raced the first: the facility is starred either way.
                _context.ChangeTracker.Clear();
            }
        }

        return await Load(clinicianId);
    }

    public async Task<List<FavoriteFacilityModel>> Remove(Guid clinicianId, Guid facilityId)
    {
        await RequireClinicianAccess(clinicianId, write: true);
        var rows = await _context.ClinicianFavoriteFacility.Where(x => x.ClinicianId == clinicianId && x.FacilityId == facilityId).ToListAsync();
        _context.ClinicianFavoriteFacility.RemoveRange(rows);
        await _context.SaveChangesAsync();
        return await Load(clinicianId);
    }

    private async Task<List<FavoriteFacilityModel>> Load(Guid clinicianId)
    {
        var now = _dateService.CurrentDate;
        var favorites = (await _context.ClinicianFavoriteFacility.AsNoTracking().Where(x => x.ClinicianId == clinicianId).Select(x => x.FacilityId).ToListAsync()).ToHashSet();
        var blocked = (await _context.FacilityClinicianBlock.AsNoTracking().Where(x => x.ClinicianId == clinicianId).Select(x => x.FacilityId).ToListAsync()).ToHashSet();
        var facilities = await _context.Facility.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        var open = await _context.Shift.AsNoTracking().Where(x => x.Status == ShiftStatusConstants.Open && x.StartTimestamp > now)
            .GroupBy(x => x.FacilityId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        var worked = await _context.Booking.AsNoTracking().Where(x => x.ClinicianId == clinicianId && x.Status == BookingStatusConstants.Completed)
            .GroupBy(x => x.Shift.FacilityId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);

        // A facility that has blocked the clinician is not listed: it could never be worked.
        return facilities.Where(x => !blocked.Contains(x.Id) || favorites.Contains(x.Id))
            .Select(x => new FavoriteFacilityModel
            {
                FacilityId = x.Id, Name = x.Name, City = x.City, State = x.State, IsFavorite = favorites.Contains(x.Id),
                OpenShifts = open.GetValueOrDefault(x.Id), ShiftsWorked = worked.GetValueOrDefault(x.Id),
            })
            .OrderByDescending(x => x.IsFavorite).ThenBy(x => x.Name).ToList();
    }
}
