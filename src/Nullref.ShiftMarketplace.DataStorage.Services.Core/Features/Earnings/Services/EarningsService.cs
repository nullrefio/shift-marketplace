using Microsoft.EntityFrameworkCore;
using NodaTime;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Services;

public interface IEarningsService
{
    [QueryMethod]
    Task<EarningsModel> Get(Guid clinicianId);
    [CommandMethod]
    Task<PayAdvanceModel> RequestAdvance(Guid clinicianId, RequestPayAdvanceModel model);
}

/// <summary>
/// A clinician's earnings and instant pay (decision P9). A clinician sees and acts on only their own; agency staff with
/// <c>ClinicianView</c> can read anyone's and <c>ClinicianManage</c> can request for anyone. A float pool shift is the facility's to pay, so it is not
/// in here. The advance leaves a row per shift (unique on the booking), so a shift is never advanced twice.
/// </summary>
[ScopedLifetime]
public class EarningsService : ServiceBase, IEarningsService
{
    private const int LineLimit = 60;
    private const int AdvanceLimit = 10;

    public EarningsService(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<EarningsModel> Get(Guid clinicianId)
    {
        await RequireClinicianAccess(clinicianId, write: false);
        var clinician = await Clinician(clinicianId);
        var now = _dateService.CurrentDate;
        var today = now.ToLocalDateTime().Date;
        var rows = await Load(clinicianId);

        var worked = rows.Where(x => x.Input.BookingStatus == BookingStatusConstants.Completed).ToList();
        var week = EarningsRules.WeekStart(today);
        var periods = new[]
        {
            ("Week", week, week.PlusDays(6)),
            ("Month", new LocalDate(today.Year, today.Month, 1), today),
            ("YearToDate", new LocalDate(today.Year, 1, 1), today),
        }.Select(p =>
        {
            var inside = worked.Where(x => x.LocalDate >= p.Item2 && x.LocalDate <= p.Item3).ToList();
            return new EarningsPeriodModel
            {
                Period = p.Item1, From = p.Item2, To = p.Item3, Shifts = inside.Count,
                Hours = inside.Sum(x => EarningsRules.Hours(x.Input)), Pay = inside.Sum(x => EarningsRules.Pay(x.Input)),
            };
        }).ToList();

        var upcoming = rows.Where(x => x.Input.BookingStatus != BookingStatusConstants.Completed).ToList();
        var eligible = rows.Where(x => EarningsRules.CanAdvance(x.Input, now)).ToList();
        var eligiblePay = eligible.Sum(x => EarningsRules.Pay(x.Input));

        var lines = upcoming.OrderBy(x => x.Input.StartUtc).Concat(worked.OrderByDescending(x => x.Input.StartUtc)).Take(LineLimit).Select(x => ToLine(x, now)).ToList();
        var advances = await _context.PayAdvance.AsNoTracking().Include(x => x.BookingList).Where(x => x.ClinicianId == clinicianId)
            .OrderByDescending(x => x.RequestedTimestamp).Take(AdvanceLimit)
            .ToListAsync();

        return new EarningsModel
        {
            ClinicianId = clinicianId, AsOf = today, Periods = periods,
            UpcomingShifts = upcoming.Count, UpcomingPay = upcoming.Sum(x => EarningsRules.Pay(x.Input)),
            Lines = lines,
            InstantPay = new InstantPayModel
            {
                EligibleShifts = eligible.Count, EligiblePay = eligiblePay, MaxAdvance = eligible.Sum(x => EarningsRules.Limit(EarningsRules.Pay(x.Input))),
                LimitPercent = EarningsRules.AdvanceLimitPercent, Fee = EarningsRules.Fee, MinimumAdvance = EarningsRules.MinimumAdvance, Destination = clinician.PayoutDestination,
            },
            Advances = advances.Select(x => x.ToModel()).ToList(),
        };
    }

    public async Task<PayAdvanceModel> RequestAdvance(Guid clinicianId, RequestPayAdvanceModel model)
    {
        model.Validate();
        await RequireClinicianAccess(clinicianId, write: true);
        var clinician = await Clinician(clinicianId);
        var now = _dateService.CurrentDate;
        var rows = await Load(clinicianId);

        var chosen = model.BookingIds is { Count: > 0 }
            ? model.BookingIds.Select(id => rows.FirstOrDefault(r => r.Input.BookingId == id)
                ?? throw new RequestValidationException(nameof(model.BookingIds), "One of those shifts is not yours to take pay on.")).ToList()
            : rows.Where(x => EarningsRules.CanAdvance(x.Input, now)).ToList();

        foreach (var row in chosen)
        {
            var status = EarningsRules.Status(row.Input, now);
            if (status != EarningStatusConstants.SignedOff)
                throw new RequestValidationException(nameof(model.BookingIds), status switch
                {
                    EarningStatusConstants.Booked => "A shift has to be worked before its pay can be taken early.",
                    EarningStatusConstants.Worked => "The facility has not signed off that shift yet.",
                    EarningStatusConstants.Advanced => "You have already taken pay early on that shift.",
                    _ => "That shift has already been paid.",
                });
        }

        var lines = chosen.Select(x => (Row: x, Pay: EarningsRules.Pay(x.Input), Advance: EarningsRules.Limit(EarningsRules.Pay(x.Input)))).ToList();
        var amount = lines.Sum(x => x.Advance);
        if (amount < EarningsRules.MinimumAdvance)
            throw new RequestValidationException(nameof(model.BookingIds), lines.Count == 0
                ? "No shift is ready for instant pay."
                : $"Instant pay starts at {EarningsRules.MinimumAdvance:C0}. Wait for another signed-off shift.");

        var advance = new DbEntity.PayAdvance
        {
            ClinicianId = clinicianId, Amount = amount, Fee = EarningsRules.Fee, Status = PayAdvanceStatusConstants.Requested, RequestedTimestamp = now,
            DestinationLabel = clinician.PayoutDestination,
        };
        foreach (var line in lines)
            advance.BookingList.Add(new DbEntity.PayAdvanceBooking { BookingId = line.Row.Input.BookingId, PayAmount = line.Pay, AdvanceAmount = line.Advance });
        _context.AddItem(advance);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // The unique row on the booking: another request took one of these shifts first.
            throw new RequestValidationException(nameof(model.BookingIds), "You have already taken pay early on one of those shifts.");
        }

        return new PayAdvanceModel
        {
            PayAdvanceId = advance.Id, Amount = amount, Fee = advance.Fee, NetAmount = amount - advance.Fee, Status = advance.Status, RequestedUtc = now,
            Destination = advance.DestinationLabel, Shifts = lines.Count,
        };
    }

    private sealed record Row(EarningInput Input, LocalDate LocalDate);

    private async Task<DbEntity.Clinician> Clinician(Guid clinicianId)
        => await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));

    /// <summary>Every agency booking of the clinician that is booked or worked, with what it has been advanced (failed advances do not count).</summary>
    private async Task<List<Row>> Load(Guid clinicianId)
    {
        var bookings = await _context.Booking.AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId && x.WorkerSource == WorkerSourceConstants.Agency
                && (x.Status == BookingStatusConstants.Confirmed || x.Status == BookingStatusConstants.CheckedIn || x.Status == BookingStatusConstants.Completed))
            .Select(x => new
            {
                x.Id, x.ShiftId, FacilityName = x.Shift.Facility.Name, UnitName = x.Shift.FacilityUnit.Name, x.Shift.Discipline,
                StartTimestamp = x.AdjustedStartTimestamp ?? x.Shift.StartTimestamp, EndTimestamp = x.AdjustedEndTimestamp ?? x.Shift.EndTimestamp,
                x.Shift.UnpaidBreakMinutes, x.Shift.PayRate, x.Shift.IncentiveAmount, x.Shift.TimeZoneId, x.Status, x.SignedOffTimestamp,
                Advanced = _context.PayAdvanceBooking.Where(a => a.BookingId == x.Id && a.PayAdvance.Status != PayAdvanceStatusConstants.Failed).Sum(a => (decimal?)a.AdvanceAmount) ?? 0m,
            })
            .ToListAsync();

        return bookings.Select(x => new Row(
            new EarningInput(x.Id, x.ShiftId, x.FacilityName, x.UnitName, x.Discipline, DateTime.SpecifyKind(x.StartTimestamp, DateTimeKind.Utc), DateTime.SpecifyKind(x.EndTimestamp, DateTimeKind.Utc),
                x.UnpaidBreakMinutes, x.PayRate, x.IncentiveAmount, x.TimeZoneId, x.Status, x.SignedOffTimestamp is null ? null : DateTime.SpecifyKind(x.SignedOffTimestamp.Value, DateTimeKind.Utc), x.Advanced),
            x.StartTimestamp.ToLocalDateTime().Date)).ToList();
    }

    private static EarningLineModel ToLine(Row row, DateTime now)
    {
        var x = row.Input;
        var pay = EarningsRules.Pay(x);
        var status = EarningsRules.Status(x, now);
        return new EarningLineModel
        {
            BookingId = x.BookingId, ShiftId = x.ShiftId, FacilityName = x.FacilityName, UnitName = x.UnitName,
            Start = x.StartUtc.ToLocalDateTime(),
            Hours = EarningsRules.Hours(x), PayRate = x.PayRate, Incentive = x.Incentive, Pay = pay, Status = status, AdvancedAmount = x.AdvancedAmount,
            CanAdvance = status == EarningStatusConstants.SignedOff, AdvanceLimit = EarningsRules.Limit(pay),
        };
    }
}
