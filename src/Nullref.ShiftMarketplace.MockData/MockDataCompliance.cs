using System.Text.Json;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Utilities;
using Nullref.ShiftMarketplace.Infrastructure;

namespace Nullref.ShiftMarketplace.MockData;

public sealed partial class MockDataGenerator
{
    private const int AuditRecentDays = 75;

    /// <summary>
    /// The compliance and audit trail. History is written straight into the tables, so it bypasses the booking service and the
    /// audit pipeline; this fills in what they would have recorded. Each booking without one gets the credentials that were valid on its shift date (from
    /// the clinician's credentials as seeded), and audit events are written for the acceptances, shift postings and cancellations of the last
    /// <see cref="AuditRecentDays"/> days, attributed to the facility's own manager. The audit table is append-only, so this only ever adds rows.
    /// </summary>
    private async Task SeedCompliance(DateTime today)
    {
        var credentials = (await _context.ClinicianCredentialSnapshot.AsNoTracking().ToListAsync()).ToLookup(x => x.ClinicianId);
        var shifts = await _context.Shift.AsNoTracking().ToDictionaryAsync(x => x.Id, x => new { x.FacilityId, x.StartTimestamp, x.EndTimestamp, x.TimeZoneId, x.Status, x.PostedTimestamp, x.CancelledTimestamp });

        var bookings = await _context.Booking.Where(x => x.EligibilitySnapshotJson == null).ToListAsync();
        foreach (var booking in bookings)
        {
            if (!shifts.TryGetValue(booking.ShiftId, out var shift)) continue;
            var zone = DateTimeZoneProviders.Tzdb[shift.TimeZoneId];
            var lastDate = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.EndTimestamp), zone).Date.ToDateOnly();
            var valid = credentials[booking.ClinicianId]
                .Where(c => c.Status == CredentialStatusConstants.Current && (c.ExpiresOn is null || c.ExpiresOn >= lastDate))
                .Select(c => new SnapshotCredential(c.CredentialType, c.Certification, c.Discipline, c.State, c.ExpiresOn))
                .ToList();
            booking.EligibilitySnapshotJson = JsonSerializer.Serialize(new EligibilitySnapshotData(booking.BookedTimestamp, lastDate, [], valid));
        }
        await _context.SaveChangesAsync();

        var managers = await _context.FacilityUser.AsNoTracking()
            .Where(x => x.AppUser.Role == UserRoleConstants.FacilityManager)
            .Select(x => new { x.FacilityId, UserId = x.AppUserId })
            .ToListAsync();
        var managerOf = managers.GroupBy(x => x.FacilityId).ToDictionary(g => g.Key, g => g.First().UserId);
        var admin = await _context.AppUser.AsNoTracking().Where(x => x.Role == UserRoleConstants.Admin).Select(x => x.Id).FirstOrDefaultAsync();
        var since = DateTime.SpecifyKind(today.AddDays(-AuditRecentDays), DateTimeKind.Utc);

        void Add(DateTime at, Guid? actor, string role, string action, string area, Guid? entityId, Guid? facilityId, string summary)
            => _context.AddItem(new AuditEvent
            {
                OccurredTimestamp = DateTime.SpecifyKind(at, DateTimeKind.Utc), ActorUserId = actor, ActorRole = role, Action = action, EntityType = area,
                EntityId = entityId, FacilityId = facilityId, Summary = summary,
            });

        foreach (var request in await _context.ShiftRequest.AsNoTracking().Where(x => x.Status == ShiftRequestStatusConstants.Accepted && x.DecidedTimestamp >= since).ToListAsync())
            if (shifts.TryGetValue(request.ShiftId, out var s) && managerOf.TryGetValue(s.FacilityId, out var manager))
                Add(request.DecidedTimestamp!.Value, manager, "FacilityManager", "AcceptBookingCommand", "Booking", request.Id, s.FacilityId, "Accept booking");

        foreach (var (id, shift) in shifts.Where(x => x.Value.PostedTimestamp >= since))
            if (managerOf.TryGetValue(shift.FacilityId, out var manager))
            {
                Add(shift.PostedTimestamp!.Value, manager, "FacilityManager", "PostShiftCommand", "Shift", id, shift.FacilityId, "Post shift");
                if (shift.Status == ShiftStatusConstants.Cancelled && shift.CancelledTimestamp is { } cancelled)
                    Add(cancelled, manager, "FacilityManager", "CancelShiftCommand", "Shift", id, shift.FacilityId, "Cancel shift");
            }

        foreach (var baseline in await _context.FacilityCostBaseline.AsNoTracking().ToListAsync())
            Add(today.AddDays(-AuditRecentDays - 5), admin == Guid.Empty ? null : admin, "Admin", "SaveBaselineValueCommand", "Value", baseline.Id, baseline.FacilityId, "Save baseline");

        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
    }
}
