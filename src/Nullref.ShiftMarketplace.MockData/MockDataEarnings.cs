using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Utilities;

namespace Nullref.ShiftMarketplace.MockData;

public sealed partial class MockDataGenerator
{
    /// <summary>
    /// Earnings and instant pay. Facilities have signed off every agency shift that ended more than a day ago (the latest shifts
    /// are still waiting, so the Earnings page shows every stage), a few clinicians have already taken some of their pay early, and the cards differ so the
    /// payout destination is not the same on every account. The demo clinician keeps the default card and at least two shifts ready for instant pay.
    /// </summary>
    private async Task SeedEarnings(DateTime now)
    {
        var from = now.AddDays(-EarningsRules.PayrollLagDays - 7);
        var worked = await _context.Booking
            .Where(b => b.Status == BookingStatusConstants.Completed && b.WorkerSource == WorkerSourceConstants.Agency && b.Shift.EndTimestamp > from && b.Shift.EndTimestamp < now.AddDays(-1))
            .Include(b => b.Shift)
            .ToListAsync();
        foreach (var booking in worked)
            booking.SignedOffTimestamp = booking.Shift.EndTimestamp.AddHours(3);

        Guid? demoId = _persona == Guid.Empty ? null : _persona;
        var recent = worked.Where(b => b.Shift.EndTimestamp.AddDays(EarningsRules.PayrollLagDays) > now).GroupBy(b => b.ClinicianId)
            .OrderBy(g => g.Key).ToList();
        foreach (var (group, index) in recent.Select((g, i) => (g, i)))
        {
            var ordered = group.OrderBy(b => b.Shift.EndTimestamp).ToList();
            var isDemo = group.Key == demoId;
            // The demo clinician took pay early on one shift and keeps the rest; about one clinician in four has done the same.
            if (!isDemo && (index % 4 != 0 || ordered.Count < 2))
                continue;
            if (isDemo && ordered.Count < 3)
                continue;

            var taken = ordered[0];
            var pay = EarningsRules.Pay(Input(taken));
            var advance = new PayAdvance
            {
                ClinicianId = group.Key, Amount = EarningsRules.Limit(pay), Fee = EarningsRules.Fee, Status = PayAdvanceStatusConstants.Paid,
                RequestedTimestamp = taken.SignedOffTimestamp!.Value.AddHours(4), PaidTimestamp = taken.SignedOffTimestamp.Value.AddHours(4).AddMinutes(1),
                DestinationLabel = "Debit card ending 4242", ProviderReference = $"po_seed{index:0000}",
            };
            advance.BookingList.Add(new PayAdvanceBooking { BookingId = taken.Id, PayAmount = pay, AdvanceAmount = advance.Amount });
            _context.AddItem(advance);
        }

        var clinicians = await _context.Clinician.Where(c => c.Id != _persona).OrderBy(c => c.Id).ToListAsync();
        foreach (var (clinician, index) in clinicians.Select((c, i) => (c, i)))
            if (index % 3 != 0)
                clinician.PayoutDestination = $"Debit card ending {1000 + index * 37 % 8999:0000}";

        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
    }

    private static EarningInput Input(Booking b)
        => new(b.Id, b.ShiftId, "", "", b.Shift.Discipline, DateTime.SpecifyKind(b.Shift.StartTimestamp, DateTimeKind.Utc), DateTime.SpecifyKind(b.Shift.EndTimestamp, DateTimeKind.Utc),
            b.Shift.UnpaidBreakMinutes, b.Shift.PayRate, b.Shift.IncentiveAmount, b.Shift.TimeZoneId, b.Status, b.SignedOffTimestamp, 0m);
}
