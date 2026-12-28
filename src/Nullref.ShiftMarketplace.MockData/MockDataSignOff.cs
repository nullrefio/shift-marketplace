using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Utilities;

namespace Nullref.ShiftMarketplace.MockData;

public sealed partial class MockDataGenerator
{
    private static readonly string[] s_shortened =
    [
        "Sent home early, census was low", "Left early once the unit was covered", "Floated to another unit for the last hour",
    ];

    private static readonly string[] s_extended =
    [
        "Stayed to finish the handover", "Held over for a late admission", "Covered the next shift's first 30 minutes",
    ];

    /// <summary>
    /// Check-in places and sign-off of worked hours. Most check-ins were a short walk from the facility and a few were farther;
    /// facilities have signed off nearly every shift worked more than two days ago (a few of those were confirmed automatically after 48 hours, with an
    /// audit event, and a few with different times and a reason), and the last two days' shifts are still waiting so the sign-off screen has rows.
    /// </summary>
    private async Task SeedSignOff(DateTime now)
    {
        var facilities = await _context.Facility.AsNoTracking().ToDictionaryAsync(x => x.Id);
        var facilityUsers = (await _context.FacilityUser.AsNoTracking().OrderBy(x => x.AppUserId).Select(x => new { x.FacilityId, x.AppUserId }).ToListAsync())
            .GroupBy(x => x.FacilityId).ToDictionary(g => g.Key, g => g.First().AppUserId);
        var bookings = await _context.Booking
            .Include(x => x.Shift)
            .Where(x => (x.Status == BookingStatusConstants.Completed || x.Status == BookingStatusConstants.CheckedIn) && x.CheckInTimestamp != null)
            .OrderBy(x => x.Id)
            .ToListAsync();

        // Rows already saved, plus any still pending in the tracker (a service's Enqueue adds one without saving): either would collide with ix_timesheet_push_booking_id.
        var pushed = (await _context.TimesheetPush.AsNoTracking().Select(x => x.BookingId).ToListAsync()).ToHashSet();
        pushed.UnionWith(_context.TimesheetPush.Local.Select(x => x.BookingId));
        var cutoff = now.AddHours(-SignOffRules.AutoSignAfterHours);
        foreach (var booking in bookings)
        {
            var facility = facilities[booking.Shift.FacilityId];
            Place(booking, facility, checkIn: true, outsideChance: 0.04);
            if (booking.CheckOutTimestamp is not null)
                Place(booking, facility, checkIn: false, outsideChance: 0.02);

            if (booking.Status != BookingStatusConstants.Completed || booking.CheckOutTimestamp is not { } checkedOut)
                continue;

            if (booking.SignedOffTimestamp is null && checkedOut > cutoff)
                continue;   // still waiting for the facility

            var roll = _rng.NextDouble();
            var automatic = roll < 0.12;
            booking.SignedOffAutomatically = automatic;
            booking.SignedOffTimestamp ??= automatic ? SignOffRules.AutoSignDue(checkedOut) : checkedOut.AddHours(2 + _rng.NextDouble() * 26);
            if (!automatic && facilityUsers.TryGetValue(facility.Id, out var user))
                booking.SignedOffByUserId = user;

            // Some hours were changed, but only on shifts old enough that regular payroll has paid them (an advance was never taken on these).
            if (!automatic && roll is > 0.12 and < 0.19 && booking.WorkerSource == WorkerSourceConstants.Agency && checkedOut < now.AddDays(-EarningsRules.PayrollLagDays - 7))
            {
                var shorter = _rng.NextDouble() < 0.6;
                booking.AdjustedStartTimestamp = booking.Shift.StartTimestamp.AddMinutes(shorter ? 30 * (1 + _rng.Next(2)) : 0);
                booking.AdjustedEndTimestamp = booking.Shift.EndTimestamp.AddMinutes(shorter ? 0 : 30 * (1 + _rng.Next(2)));
                if (shorter && _rng.NextDouble() < 0.5)
                    booking.AdjustedEndTimestamp = booking.Shift.EndTimestamp.AddMinutes(-30);
                booking.SignOffNote = (shorter ? s_shortened : s_extended)[_rng.Next(3)];
            }

            if (booking.WorkerSource == WorkerSourceConstants.Agency && pushed.Add(booking.Id))
                _context.AddItem(new TimesheetPush
                {
                    BookingId = booking.Id, Status = TimesheetPushStatusConstants.Sent, AttemptCount = 1, ExternalId = $"TS-{booking.Id.ToString("N")[..10].ToUpperInvariant()}",
                    LastAttemptTimestamp = booking.SignedOffTimestamp.Value.AddMinutes(10),
                });

            if (automatic)
                _context.AddItem(new AuditEvent
                {
                    OccurredTimestamp = booking.SignedOffTimestamp.Value, Action = "AutoSignOffBooking", EntityType = "Booking", EntityId = booking.Id, FacilityId = facility.Id,
                    Summary = $"Hours signed off automatically, {SignOffRules.AutoSignAfterHours} hours after check-out with no answer from the facility",
                });
        }

        await _context.SaveChangesAsync();
    }

    /// <summary>Writes where the clinician was and how far that is from the facility: a short walk, or now and then well away.</summary>
    private void Place(Booking booking, Facility facility, bool checkIn, double outsideChance)
    {
        if (facility.Latitude is null || facility.Longitude is null)
            return;

        var outside = _rng.NextDouble() < outsideChance;
        var meters = outside ? facility.GeofenceRadiusMeters + 300 + _rng.Next(5000) : 15 + _rng.Next(Math.Max(20, facility.GeofenceRadiusMeters - 120));
        var bearing = _rng.NextDouble() * Math.PI * 2;
        var latitude = Math.Round(facility.Latitude.Value + Math.Cos(bearing) * meters / 111_320d, 4);
        var longitude = Math.Round(facility.Longitude.Value + Math.Sin(bearing) * meters / (111_320d * Math.Cos(facility.Latitude.Value * Math.PI / 180d)), 4);
        var distance = Geofence.DistanceMeters(latitude, longitude, facility.Latitude, facility.Longitude);
        if (checkIn)
        {
            booking.CheckInLatitude = latitude;
            booking.CheckInLongitude = longitude;
            booking.CheckInDistanceMeters = distance;
        }
        else
        {
            booking.CheckOutLatitude = latitude;
            booking.CheckOutLongitude = longitude;
            booking.CheckOutDistanceMeters = distance;
        }

        booking.OutsideGeofence |= Geofence.IsOutside(distance, facility.GeofenceRadiusMeters);
    }
}
