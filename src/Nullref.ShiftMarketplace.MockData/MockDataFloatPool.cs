namespace Nullref.ShiftMarketplace.MockData;

public sealed partial class MockDataGenerator
{
    /// <summary>
    /// Each facility's float pool, chosen after the history is simulated: ten to twenty of the clinicians who actually worked the most
    /// shifts there join the pool, and their bookings at that facility count as pool work, so the pool page, the Value page and the fee line all have real
    /// hours behind them. Two members of every second facility have since left, so the page shows both lists.
    /// </summary>
    private async Task SeedFloatPool(DateTime today)
    {
        var worked = await (from b in _context.Booking
                            join s in _context.Shift on b.ShiftId equals s.Id
                            where b.Status == BookingStatusConstants.Completed
                            group b by new { s.FacilityId, b.ClinicianId } into g
                            select new { g.Key.FacilityId, g.Key.ClinicianId, Count = g.Count() }).ToListAsync();

        var day = DateOnly.FromDateTime(today);
        var facilities = worked.GroupBy(x => x.FacilityId).OrderBy(x => x.Key).ToList();
        foreach (var (group, index) in facilities.Select((g, i) => (g, i)))
        {
            var size = 10 + index * 3 % 11; // ten to twenty members, as the pool page needs to look lived in
            var chosen = group.Where(x => x.Count >= 2 && x.ClinicianId != _persona).OrderByDescending(x => x.Count).ThenBy(x => x.ClinicianId).Take(size).ToList();
            foreach (var (member, position) in chosen.Select((m, p) => (m, p)))
            {
                var left = index % 2 == 1 && position >= chosen.Count - 2 && chosen.Count > 2;
                _context.AddItem(new FloatPoolMember
                {
                    FacilityId = group.Key, ClinicianId = member.ClinicianId, HomeUnitIds = [],
                    ActiveFrom = day.AddMonths(-6), ActiveTo = left ? day.AddDays(-10) : null,
                });
                var shiftIds = _context.Shift.Where(s => s.FacilityId == group.Key).Select(s => s.Id);
                await _context.Booking.Where(b => b.ClinicianId == member.ClinicianId && shiftIds.Contains(b.ShiftId))
                    .ExecuteUpdateAsync(set => set.SetProperty(b => b.WorkerSource, WorkerSourceConstants.FacilityFloatPool));
            }
        }

        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
    }
}
