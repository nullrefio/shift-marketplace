using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Services;

/// <summary>
/// Loads the plain facts the calculators work on. Internal to the service layer: it checks no permission and applies no scope, so every
/// caller (the analytics service, the report service) does that first and passes the facility it settled on.
/// </summary>
public interface IAnalyticsFactSource
{
    /// <summary>Non-draft shifts that start on a facility-local date between the two dates.</summary>
    Task<List<ShiftFact>> LoadShifts(LocalDate from, LocalDate to, Guid? facilityId);

    /// <summary>Bookings on those shifts that came due, for reliability.</summary>
    Task<List<BookingFact>> LoadBookings(IReadOnlyCollection<Guid> shiftIds);

    /// <summary>The clinicians (optionally only those who ever worked at a facility) with every shift they worked up to <paramref name="asOfUtc"/>.</summary>
    Task<List<PoolClinicianFact>> LoadPool(Guid? facilityId, DateTime asOfUtc);

    /// <summary>Every shift offer sent for the shifts, with how far each got.</summary>
    Task<List<OfferFact>> LoadOffers(IReadOnlyCollection<ShiftFact> shifts);

    /// <summary>For each filled shift whose facility ran an escalation plan on it, the last step that had run when it was filled.</summary>
    Task<List<EscalationFillFact>> LoadEscalationFills(IReadOnlyCollection<ShiftFact> shifts);
}

[ScopedLifetime]
public class AnalyticsFactSource : ServiceBase, IAnalyticsFactSource
{
    public AnalyticsFactSource(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<List<ShiftFact>> LoadShifts(LocalDate from, LocalDate to, Guid? facilityId)
    {
        var scope = _context.Shift.AsNoTracking().Where(x => x.Status != ShiftStatusConstants.Draft);
        if (facilityId is not null)
            scope = scope.Where(x => x.FacilityId == facilityId);

        // Shift days are facility-local, so the range is cut once per zone the shifts are in.
        var zones = await scope.Select(x => x.TimeZoneId).Distinct().ToListAsync();
        var rows = await scope.Where(ShiftDateFilter.LocalDateRange(zones, from, to))
            .Select(x => new
            {
                x.Id, x.FacilityId, FacilityName = x.Facility.Name, x.FacilityUnitId, UnitName = x.FacilityUnit.Name, x.Discipline, x.FacilityUnit.UnitType, x.ShiftType, x.StartTimestamp, x.EndTimestamp, x.TimeZoneId,
                x.UnpaidBreakMinutes, x.BillRate, x.PayRate, x.IncentiveAmount, x.Status, x.CancellationReason, x.PostedTimestamp, x.FilledTimestamp, x.EligibleCountAtPost,
                Fees = x.BookingList.Where(b => b.Status == BookingStatusConstants.CancelledByFacility).Sum(b => b.CancellationFeeAmount),
                Source = x.BookingList.Where(b => b.Status == BookingStatusConstants.Confirmed || b.Status == BookingStatusConstants.CheckedIn || b.Status == BookingStatusConstants.Completed)
                    .Select(b => (WorkerSourceConstants?)b.WorkerSource).FirstOrDefault(),
                PoolFee = x.Facility.FloatPoolFeePerHour,
                SignedOff = x.BookingList.Where(b => b.Status == BookingStatusConstants.Completed && b.SignedOffTimestamp != null)
                    .Select(b => new { b.AdjustedStartTimestamp, b.AdjustedEndTimestamp }).FirstOrDefault(),
            })
            .ToListAsync();

        return rows.Select(x =>
        {
            // A float pool shift is the facility's own worker (P7): no agency bill or pay rate and no incentive, only the platform fee (P8) once worked.
            var pool = x.Source == WorkerSourceConstants.FacilityFloatPool;
            var hours = Math.Max(0m, (decimal)(x.EndTimestamp - x.StartTimestamp).TotalHours - x.UnpaidBreakMinutes / 60m);
            return new ShiftFact
        {
            ShiftId = x.Id,
            FacilityId = x.FacilityId,
            FacilityName = x.FacilityName,
            FacilityUnitId = x.FacilityUnitId,
            UnitName = x.UnitName,
            Discipline = x.Discipline,
            UnitType = x.UnitType,
            ShiftType = x.ShiftType,
            LocalDate = x.StartTimestamp.ToLocalDateTime().Date,
            StartUtc = x.StartTimestamp,
            EndUtc = x.EndTimestamp,
            // Hours the facility signed off with different times replace the scheduled ones in the billed hours (P2).
            SignedOffHours = x.SignedOff is { AdjustedStartTimestamp: not null, AdjustedEndTimestamp: not null }
                ? SignOffRules.BilledHours(x.StartTimestamp, x.EndTimestamp, x.SignedOff.AdjustedStartTimestamp, x.SignedOff.AdjustedEndTimestamp, x.UnpaidBreakMinutes)
                : null,
            UnpaidBreakMinutes = x.UnpaidBreakMinutes,
            BillRate = pool ? 0m : x.BillRate,
            PayRate = pool ? 0m : x.PayRate,
            IncentiveAmount = pool ? 0m : x.IncentiveAmount,
            WorkerSource = pool ? WorkerSourceConstants.FacilityFloatPool : WorkerSourceConstants.Agency,
            PlatformFee = pool && x.Status == ShiftStatusConstants.Completed ? Math.Round(x.PoolFee * hours, 2) : 0m,
            Status = x.Status,
            CancellationReason = x.CancellationReason,
            PostedUtc = x.PostedTimestamp,
            FilledUtc = x.FilledTimestamp,
            EligibleCountAtPost = x.EligibleCountAtPost,
            CancellationFees = x.Fees,
        };
        }).ToList();
    }

    public async Task<List<BookingFact>> LoadBookings(IReadOnlyCollection<Guid> shiftIds)
    {
        var ids = shiftIds.ToList();
        return await _context.Booking.AsNoTracking()
            .Where(x => ids.Contains(x.ShiftId))
            .Select(x => new BookingFact
            {
                BookingId = x.Id,
                ShiftId = x.ShiftId,
                ClinicianId = x.ClinicianId,
                ClinicianName = x.Clinician.FirstName + " " + x.Clinician.LastName,
                Discipline = x.Shift.Discipline,
                FacilityId = x.Shift.FacilityId,
                FacilityName = x.Shift.Facility.Name,
                Status = x.Status,
                ShiftStartUtc = x.Shift.StartTimestamp,
                ShiftEndUtc = x.Shift.EndTimestamp,
                UnpaidBreakMinutes = x.Shift.UnpaidBreakMinutes,
                BillRate = x.Shift.BillRate,
                CheckInUtc = x.CheckInTimestamp,
                CancelledUtc = x.CancelledTimestamp,
                ClinicianCancelWindowHours = x.Shift.Facility.ClinicianCancelWindowHours,
                LateCheckInGraceMinutes = x.Shift.Facility.LateCheckInGraceMinutes,
            })
            .ToListAsync();
    }

    public async Task<List<PoolClinicianFact>> LoadPool(Guid? facilityId, DateTime asOfUtc)
    {
        var workedRows = await _context.Booking.AsNoTracking()
            .Where(x => x.Status == BookingStatusConstants.Completed && x.Shift.StartTimestamp < asOfUtc && (facilityId == null || x.Shift.FacilityId == facilityId))
            .Select(x => new { x.ClinicianId, x.Shift.FacilityId, x.Shift.StartTimestamp, x.Shift.EndTimestamp, x.Shift.UnpaidBreakMinutes })
            .ToListAsync();
        var worked = workedRows.ToLookup(x => x.ClinicianId);

        var clinicians = await _context.Clinician.AsNoTracking().Where(x => x.IsActive).Select(x => new { x.Id, x.Discipline }).ToListAsync();
        var windows = (await _context.ClinicianAvailability.AsNoTracking()
                .Where(x => x.Kind == AvailabilityKindConstants.Weekly && x.StartMinuteOfDay != null && x.EndMinuteOfDay != null)
                .Select(x => new { x.ClinicianId, Minutes = x.EndMinuteOfDay!.Value - x.StartMinuteOfDay!.Value })
                .ToListAsync())
            .GroupBy(x => x.ClinicianId).ToDictionary(g => g.Key, g => g.Sum(x => x.Minutes) / 60m);

        return clinicians
            .Where(x => facilityId is null || worked[x.Id].Any())
            .Select(x => new PoolClinicianFact(
                x.Id,
                x.Discipline,
                windows.TryGetValue(x.Id, out var hours) && hours > 0 ? Math.Min(hours, 40m) : ClinicianPoolCalculator.DefaultWeeklyHours,
                worked[x.Id].Select(w => new WorkedShiftFact(w.FacilityId, w.StartTimestamp, Math.Max(0m, (decimal)(w.EndTimestamp - w.StartTimestamp).TotalHours - w.UnpaidBreakMinutes / 60m))).ToList()))
            .ToList();
    }

    public async Task<List<OfferFact>> LoadOffers(IReadOnlyCollection<ShiftFact> shifts)
    {
        var ids = shifts.Select(x => x.ShiftId).ToList();
        var byShift = shifts.ToDictionary(x => x.ShiftId);

        var offered = await _context.NotificationLog.AsNoTracking()
            .Where(x => x.Kind == NotificationKindConstants.ShiftOffered && x.Status == NotificationStatusConstants.Sent && x.ClinicianId != null && x.ShiftId != null && ids.Contains(x.ShiftId!.Value))
            .Select(x => new { ShiftId = x.ShiftId!.Value, ClinicianId = x.ClinicianId!.Value, x.Channel })
            .Distinct()
            .ToListAsync();
        var views = (await _context.ShiftView.AsNoTracking().Where(x => ids.Contains(x.ShiftId)).Select(x => new { x.ShiftId, x.ClinicianId }).Distinct().ToListAsync())
            .Select(x => (x.ShiftId, x.ClinicianId)).ToHashSet();
        var requests = (await _context.ShiftRequest.AsNoTracking().Where(x => ids.Contains(x.ShiftId)).Select(x => new { x.ShiftId, x.ClinicianId }).Distinct().ToListAsync())
            .Select(x => (x.ShiftId, x.ClinicianId)).ToHashSet();
        var bookings = (await _context.Booking.AsNoTracking().Where(x => ids.Contains(x.ShiftId)).Select(x => new { x.ShiftId, x.ClinicianId, x.Status }).ToListAsync())
            .GroupBy(x => (x.ShiftId, x.ClinicianId)).ToDictionary(g => g.Key, g => g.Select(x => x.Status).ToList());

        return offered.Select(o =>
        {
            var shift = byShift[o.ShiftId];
            var pair = (o.ShiftId, o.ClinicianId);
            var statuses = bookings.TryGetValue(pair, out var list) ? list : [];
            return new OfferFact(o.ShiftId, o.ClinicianId, shift.FacilityId, shift.FacilityName, shift.Discipline, o.Channel,
                views.Contains(pair), requests.Contains(pair) || statuses.Count > 0, statuses.Count > 0, statuses.Contains(BookingStatusConstants.Completed));
        }).ToList();
    }

    public async Task<List<EscalationFillFact>> LoadEscalationFills(IReadOnlyCollection<ShiftFact> shifts)
    {
        var filled = shifts.Where(x => x.IsFilled && x.FilledUtc != null).ToDictionary(x => x.ShiftId, x => x.FilledUtc!.Value);
        var ids = filled.Keys.ToList();
        var events = await _context.ShiftEscalationEvent.AsNoTracking().Where(x => ids.Contains(x.ShiftId))
            .Select(x => new { x.ShiftId, x.Action, x.Position, x.AppliedTimestamp }).ToListAsync();
        return events.GroupBy(x => x.ShiftId)
            .Select(g => new EscalationFillFact(g.Key, g.Where(e => e.AppliedTimestamp <= filled[g.Key]).OrderBy(e => e.AppliedTimestamp).ThenBy(e => e.Position).Select(e => (EscalationActionConstants?)e.Action).LastOrDefault()))
            .ToList();
    }
}
