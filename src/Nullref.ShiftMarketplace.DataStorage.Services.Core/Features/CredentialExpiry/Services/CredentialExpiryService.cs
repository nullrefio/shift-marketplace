using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Utilities;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Services;

public interface ICredentialExpiryService
{
    /// <summary>The credentials that run out soon, soonest first, one page at a time.</summary>
    [QueryMethod("List")]
    Task<PaginatedResponseModel<CredentialExpiryRowModel, CredentialExpiryFilterModel>> ListRows(CredentialExpiryFilterModel filter);

    /// <summary>The counts for every credential the filter matches. Paging is ignored.</summary>
    [QueryMethod("GetSummary")]
    Task<CredentialExpiryModel> GetSummary(CredentialExpiryFilterModel filter);
}

/// <summary>The expiry radar: credentials that run out soon, and the confirmed shifts that would be at risk. Needs <c>ClinicianView</c>.</summary>
[ScopedLifetime]
public class CredentialExpiryService : ServiceBase, ICredentialExpiryService
{
    public CredentialExpiryService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<PaginatedResponseModel<CredentialExpiryRowModel, CredentialExpiryFilterModel>> ListRows(CredentialExpiryFilterModel filter)
    {
        filter.Validate();
        await RequirePermission(PermissionConstants.ClinicianView);

        var today = DateOnly.FromDateTime(_dateService.CurrentDate);
        var upcoming = new List<UpcomingBooking>();
        return await Snapshots(filter, today).Include(x => x.Clinician)
            .Mapper(filter,
                async (DbEntity.ClinicianCredentialSnapshot[] items) => upcoming = await LoadUpcoming(items.Select(x => x.ClinicianId).Distinct().ToList()),
                x => x.ToListModel(today, upcoming))
            .ApplySort()
            .ToPagedModel(_context);
    }

    public async Task<CredentialExpiryModel> GetSummary(CredentialExpiryFilterModel filter)
    {
        filter.Validate();
        await RequirePermission(PermissionConstants.ClinicianView);

        var today = DateOnly.FromDateTime(_dateService.CurrentDate);
        var matching = Snapshots(filter, today);
        var snapshots = await matching.Select(x => new { x.ClinicianId, ExpiresOn = x.ExpiresOn!.Value }).ToListAsync();
        var upcoming = await LoadUpcoming(matching.Select(x => x.ClinicianId));

        var model = new CredentialExpiryModel();
        foreach (var s in snapshots)
        {
            var days = s.ExpiresOn.DayNumber - today.DayNumber;
            if (days <= 30) model.Within30++;
            if (days <= 60) model.Within60++;
            model.Within90++;
            model.ShiftsAtRisk += upcoming.ShiftsAfter(s.ClinicianId, s.ExpiresOn);
        }

        return model;
    }

    /// <summary>Current credentials of active clinicians that run out inside the window.</summary>
    private IQueryable<DbEntity.ClinicianCredentialSnapshot> Snapshots(CredentialExpiryFilterModel filter, DateOnly today)
    {
        var limit = today.AddDays(filter.Days);
        var query = _context.ClinicianCredentialSnapshot.AsNoTracking()
            .Where(x => x.ExpiresOn != null && x.ExpiresOn <= limit && x.Status == CredentialStatusConstants.Current && x.Clinician.IsActive);
        if (filter.Discipline is { } discipline)
            query = query.Where(x => x.Clinician.Discipline == discipline);
        return query;
    }

    private Task<List<UpcomingBooking>> LoadUpcoming(IEnumerable<Guid> clinicianIds)
    {
        var now = _dateService.CurrentDate;
        return _context.Booking.AsNoTracking()
            .Where(b => clinicianIds.Contains(b.ClinicianId) && b.Status == BookingStatusConstants.Confirmed && b.Shift.StartTimestamp > now)
            .Select(b => new UpcomingBooking(b.ClinicianId, b.Shift.StartTimestamp)).ToListAsync();
    }
}
