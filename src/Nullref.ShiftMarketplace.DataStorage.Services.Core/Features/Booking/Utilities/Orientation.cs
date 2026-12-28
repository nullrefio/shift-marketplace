using Microsoft.EntityFrameworkCore;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Utilities;

/// <summary>
/// Orientation: a clinician working at a facility for the first time sees an "Orientation" badge and the facility's orientation
/// note. It is not stored: it is true while the booking is upcoming (confirmed or checked in) and the clinician has no completed shift at that facility,
/// so it clears by itself after the first completed shift.
/// </summary>
public static class Orientation
{
    /// <summary>The (clinician, facility) pairs among <paramref name="pairs"/> where the clinician has already completed a shift.</summary>
    public static async Task<HashSet<(Guid ClinicianId, Guid FacilityId)>> Completed(DataContext context, IReadOnlyCollection<(Guid ClinicianId, Guid FacilityId)> pairs)
    {
        if (pairs.Count == 0)
            return [];

        var clinicianIds = pairs.Select(x => x.ClinicianId).Distinct().ToList();
        var facilityIds = pairs.Select(x => x.FacilityId).Distinct().ToList();
        var found = await context.Booking.AsNoTracking()
            .Where(x => x.Status == BookingStatusConstants.Completed && clinicianIds.Contains(x.ClinicianId) && facilityIds.Contains(x.Shift.FacilityId))
            .Select(x => new { x.ClinicianId, x.Shift.FacilityId })
            .Distinct()
            .ToListAsync();
        return found.Select(x => (x.ClinicianId, x.FacilityId)).ToHashSet();
    }

    public static bool Needs(BookingStatusConstants status, Guid clinicianId, Guid facilityId, HashSet<(Guid ClinicianId, Guid FacilityId)> completed)
        => status is BookingStatusConstants.Confirmed or BookingStatusConstants.CheckedIn && !completed.Contains((clinicianId, facilityId));
}
