using Nullref.Common.ModelBases.Exceptions;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Services;

public interface IFloatPoolService
{
    [QueryMethod]
    Task<FloatPoolModel> Get(Guid facilityId);
    [CommandMethod]
    Task<FloatPoolModel> Add(Guid facilityId, AddFloatPoolMemberModel model);
    [CommandMethod]
    Task<FloatPoolModel> Remove(Guid facilityId, Guid clinicianId);
    [CommandMethod]
    Task<FloatPoolModel> SaveSettings(Guid facilityId, SaveFloatPoolSettingsModel model);
}

/// <summary>
/// A facility's own float pool (decision P7). A facility manager manages only their own facility's pool; the agency admin any.
/// Members are offered the facility's shifts first (see <c>IEscalationEngine</c>); a pool booking is the facility's worker, not the agency's.
/// </summary>
[ScopedLifetime]
public class FloatPoolService : ServiceBase, IFloatPoolService
{
    private readonly INotificationService _notifications;

    public FloatPoolService(IServiceConfiguration serviceConfiguration, INotificationService notifications)
        : base(serviceConfiguration)
    {
        _notifications = notifications.ThrowIfArgumentNull();
    }

    public async Task<FloatPoolModel> Get(Guid facilityId)
    {
        await RequirePermission(PermissionConstants.FloatPoolManage);
        await GetVisibleFacility(facilityId);
        return await Load(facilityId);
    }

    public async Task<FloatPoolModel> Add(Guid facilityId, AddFloatPoolMemberModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.FloatPoolManage);
        var facility = await GetVisibleFacility(facilityId);

        var clinician = await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Email == model.Email && x.IsActive)
            ?? throw new RequestValidationException(nameof(model.Email), "No active clinician has that email. Ask them to register with the agency first.");
        var units = await _context.FacilityUnit.AsNoTracking().Where(x => x.FacilityId == facilityId).Select(x => x.Id).ToListAsync();
        if (model.HomeUnitIds.Any(x => !units.Contains(x)))
            throw new RequestValidationException(nameof(model.HomeUnitIds), "Choose units of this facility.");

        var today = FloatPoolRules.Today(_dateService.CurrentDate);
        var member = await _context.FloatPoolMember.FirstOrDefaultAsync(x => x.FacilityId == facilityId && x.ClinicianId == clinician.Id);
        if (member is not null && FloatPoolRules.IsActive(member, today))
            throw new EntityExistsException(nameof(_context.FloatPoolMember));

        if (member is null)
        {
            member = new DbEntity.FloatPoolMember { FacilityId = facilityId, ClinicianId = clinician.Id };
            _context.AddItem(member);
        }

        member.HomeUnitIds = model.HomeUnitIds.Distinct().ToList();
        member.ActiveFrom = today;
        member.ActiveTo = null;
        await _context.SaveChangesAsync();

        await _notifications.Send(new NotificationRequest(
            NotificationKindConstants.FloatPoolAdded, clinician.Id, clinician.AppUserId, null, $"{clinician.FirstName} {clinician.LastName}", clinician.Email,
            $"{facility.Name} added you to its float pool",
            $"{facility.Name} added you to its own float pool. You will be offered its shifts before other clinicians are, and the facility pays you directly for them."));

        return await Load(facilityId);
    }

    public async Task<FloatPoolModel> Remove(Guid facilityId, Guid clinicianId)
    {
        await RequirePermission(PermissionConstants.FloatPoolManage);
        await GetVisibleFacility(facilityId);
        var member = await _context.FloatPoolMember.FirstOrDefaultAsync(x => x.FacilityId == facilityId && x.ClinicianId == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.FloatPoolMember));

        // The member keeps working shifts they are already booked on; they are simply not offered new ones first.
        member.ActiveTo = FloatPoolRules.Today(_dateService.CurrentDate).AddDays(-1);
        await _context.SaveChangesAsync();
        return await Load(facilityId);
    }

    public async Task<FloatPoolModel> SaveSettings(Guid facilityId, SaveFloatPoolSettingsModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.FloatPoolManage);
        await GetVisibleFacility(facilityId);
        var facility = await _context.Facility.FirstAsync(x => x.Id == facilityId);
        facility.FloatPoolFirstMinutes = model.FirstMinutes;
        await _context.SaveChangesAsync();
        return await Load(facilityId);
    }

    private async Task<FloatPoolModel> Load(Guid facilityId)
    {
        var facility = await _context.Facility.AsNoTracking().FirstAsync(x => x.Id == facilityId);
        var today = FloatPoolRules.Today(_dateService.CurrentDate);
        var members = await _context.FloatPoolMember.AsNoTracking().Include(x => x.Clinician).Where(x => x.FacilityId == facilityId).ToListAsync();
        var units = await _context.FacilityUnit.AsNoTracking().Where(x => x.FacilityId == facilityId).ToDictionaryAsync(x => x.Id, x => x.Name);

        // What each member has worked here as a pool member.
        var worked = await _context.Booking.AsNoTracking()
            .Where(x => x.Shift.FacilityId == facilityId && x.WorkerSource == WorkerSourceConstants.FacilityFloatPool && x.Status == BookingStatusConstants.Completed)
            .Select(x => new { x.ClinicianId, x.Shift.StartTimestamp, x.Shift.EndTimestamp, x.Shift.UnpaidBreakMinutes })
            .ToListAsync();
        var byClinician = worked.GroupBy(x => x.ClinicianId).ToDictionary(
            g => g.Key,
            g => (Shifts: g.Count(), Hours: g.Sum(x => Math.Max(0m, (decimal)(x.EndTimestamp - x.StartTimestamp).TotalHours - x.UnpaidBreakMinutes / 60m))));

        return new FloatPoolModel
        {
            FacilityId = facilityId,
            FirstMinutes = facility.FloatPoolFirstMinutes,
            FeePerHour = facility.FloatPoolFeePerHour,
            Members = members
                .OrderByDescending(x => FloatPoolRules.IsActive(x, today)).ThenBy(x => x.Clinician.LastName).ThenBy(x => x.Clinician.FirstName)
                .Select(x => x.ToModel(today, units, byClinician)).ToList(),
        };
    }
}
