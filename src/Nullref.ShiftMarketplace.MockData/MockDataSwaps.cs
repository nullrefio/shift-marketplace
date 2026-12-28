using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;

namespace Nullref.ShiftMarketplace.MockData;

public sealed partial class MockDataGenerator
{
    /// <summary>
    /// Shift swaps and favourite facilities. Every second facility wants to approve swaps. A few upcoming bookings are offered
    /// to colleagues, always including two the demo clinician is eligible for (so the swap board is never empty), and at the approving facilities a
    /// swap is waiting for the facility manager, taken by a colleague who really is eligible. About a third of clinicians have starred the facility
    /// they have worked at most, and the demo clinician has starred hers.
    /// </summary>
    private async Task SeedSwaps(DateTime now)
    {
        var eligibility = Get<IEligibilityService>();
        var facilityIds = await _context.Facility.AsNoTracking().OrderBy(x => x.Name).Select(x => x.Id).ToListAsync();
        var approving = facilityIds.Where((_, i) => i % 2 == 1).ToHashSet();
        await _context.Facility.Where(x => approving.Contains(x.Id)).ExecuteUpdateAsync(set => set.SetProperty(x => x.SwapNeedsApproval, true));

        Guid? demoId = _persona == Guid.Empty ? null : _persona;
        var upcoming = await _context.Booking.AsNoTracking().Include(b => b.Shift).ThenInclude(s => s.Facility).Include(b => b.Shift).ThenInclude(s => s.FacilityUnit)
            .Where(b => b.Status == BookingStatusConstants.Confirmed && b.WorkerSource == WorkerSourceConstants.Agency && b.Shift.StartTimestamp > now.AddDays(1))
            .OrderBy(b => b.Shift.StartTimestamp).ThenBy(b => b.Id).Take(400).ToListAsync();

        var offered = new HashSet<Guid>();
        var offeredSwaps = 0;
        if (demoId is { } demo)
        {
            foreach (var booking in upcoming.Where(b => b.ClinicianId != demo))
            {
                if (offeredSwaps == 2)
                    break;
                if (!(await eligibility.EvaluateMany(booking.Shift, [demo]))[demo].IsEligible)
                    continue;
                AddSwap(booking, SwapStatusConstants.Open, null, offeredSwaps == 0 ? "Family event that day." : null, now);
                offered.Add(booking.Id);
                offeredSwaps++;
            }
        }

        // A few more open offers around the facilities.
        foreach (var booking in upcoming.Where(b => !offered.Contains(b.Id)).Where((_, i) => i % 23 == 0).Take(8))
        {
            AddSwap(booking, SwapStatusConstants.Open, null, null, now);
            offered.Add(booking.Id);
        }

        // At each approving facility, one swap is waiting for the facility manager.
        foreach (var facilityId in approving)
        {
            var booking = upcoming.FirstOrDefault(b => b.Shift.FacilityId == facilityId && !offered.Contains(b.Id));
            if (booking is null)
                continue;
            var candidates = await _context.Clinician.AsNoTracking().Where(c => c.IsActive && c.Discipline == booking.Shift.Discipline && c.Id != booking.ClinicianId && c.Id != demoId)
                .OrderBy(c => c.Id).Take(40).Select(c => c.Id).ToListAsync();
            var results = await eligibility.EvaluateMany(booking.Shift, candidates);
            var taker = candidates.FirstOrDefault(id => results[id].IsEligible);
            if (taker == Guid.Empty)
                continue;
            AddSwap(booking, SwapStatusConstants.PendingApproval, taker, "Switching with a colleague.", now);
            offered.Add(booking.Id);
        }

        // Favourite facilities: the facility each of a third of the clinicians has worked at most.
        var worked = await (from b in _context.Booking.AsNoTracking()
                            where b.Status == BookingStatusConstants.Completed
                            group b by new { b.ClinicianId, b.Shift.FacilityId } into g
                            select new { g.Key.ClinicianId, g.Key.FacilityId, Count = g.Count() }).ToListAsync();
        foreach (var (clinician, index) in worked.GroupBy(x => x.ClinicianId).OrderBy(g => g.Key).Select((g, i) => (g, i)))
        {
            if (clinician.Key != demoId && index % 3 != 0)
                continue;
            var best = clinician.OrderByDescending(x => x.Count).ThenBy(x => x.FacilityId).First();
            _context.AddItem(new ClinicianFavoriteFacility { ClinicianId = best.ClinicianId, FacilityId = best.FacilityId });
        }

        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
    }

    private void AddSwap(Booking booking, SwapStatusConstants status, Guid? taker, string? note, DateTime now)
        => _context.AddItem(new ShiftSwap
        {
            BookingId = booking.Id, ShiftId = booking.ShiftId, OfferedByClinicianId = booking.ClinicianId, Status = status, Note = note, OfferedTimestamp = now.AddHours(-3),
            TakerClinicianId = taker, TakenTimestamp = taker is null ? null : now.AddHours(-1),
        });
}
