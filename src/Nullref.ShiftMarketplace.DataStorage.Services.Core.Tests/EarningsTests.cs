using Nullref.Common.ModelBases.Exceptions;
using System.Text.Json;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>decision P9: pay rules on plain values, then earnings and instant pay through the service.</summary>
public class EarningsRulesTests
{
    private static readonly DateTime Start = new(2026, 10, 10, 12, 0, 0, DateTimeKind.Utc);

    private static EarningInput Input(BookingStatusConstants status = BookingStatusConstants.Completed, DateTime? signedOff = null, decimal advanced = 0m, decimal incentive = 0m, DateTime? start = null)
        => new(Guid.NewGuid(), Guid.NewGuid(), "North", "ICU", DisciplineConstants.RegisteredNurse, start ?? Start, (start ?? Start).AddHours(12), 30, 60m, incentive, "America/Chicago", status, signedOff, advanced);

    [Fact]
    public void Pay_IsTheRateTimesHoursLessTheBreak_PlusTheIncentive()
    {
        var x = Input(incentive: 20m);

        Assert.Equal(11.5m, EarningsRules.Hours(x));
        Assert.Equal(710m, EarningsRules.Pay(x)); // 60 x 11.5 + 20
    }

    [Theory]
    [InlineData(710.00, 497.00)]
    [InlineData(100.99, 70.69)] // 70.693 rounds down, never up
    [InlineData(0.01, 0.00)]
    public void TheAdvanceLimit_IsSeventyPercent_RoundedDownToTheCent(double pay, double limit)
        => Assert.Equal((decimal)limit, EarningsRules.Limit((decimal)pay));

    [Fact]
    public void Status_FollowsTheShiftFromBookedToPaid()
    {
        var now = Start.AddDays(2);
        Assert.Equal(EarningStatusConstants.Booked, EarningsRules.Status(Input(BookingStatusConstants.Confirmed), now));
        Assert.Equal(EarningStatusConstants.Worked, EarningsRules.Status(Input(), now));
        Assert.Equal(EarningStatusConstants.SignedOff, EarningsRules.Status(Input(signedOff: Start.AddDays(1)), now));
        Assert.Equal(EarningStatusConstants.Advanced, EarningsRules.Status(Input(signedOff: Start.AddDays(1), advanced: 400m), now));
        Assert.Equal(EarningStatusConstants.Paid, EarningsRules.Status(Input(signedOff: Start.AddDays(1), advanced: 400m), Start.AddDays(30)));
        Assert.True(EarningsRules.CanAdvance(Input(signedOff: Start.AddDays(1)), now));
        Assert.False(EarningsRules.CanAdvance(Input(), now));
        Assert.False(EarningsRules.CanAdvance(Input(signedOff: Start.AddDays(1), advanced: 400m), now));
    }
}

public class EarningsServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 10, 16, 15, 0, 0, DateTimeKind.Utc); // a Friday
    private readonly Scenario _s = new();

    public EarningsServiceTests() => _s.H.Clock.Set(Now);

    public void Dispose() => _s.Dispose();

    private IEarningsService Earnings => _s.H.Get<IEarningsService>();

    private async Task<Booking> AddBooking(DateTime start, BookingStatusConstants status = BookingStatusConstants.Completed, bool signedOff = true, decimal incentive = 0m,
        WorkerSourceConstants source = WorkerSourceConstants.Agency, Clinician? clinician = null)
    {
        var shift = new Shift
        {
            FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse, StartTimestamp = start, EndTimestamp = start.AddHours(12),
            TimeZoneId = _s.Facility.TimeZoneId, ShiftType = ShiftTypeConstants.Day, UnpaidBreakMinutes = 30, BillRate = 100m, PayRate = 60m, IncentiveAmount = incentive,
            Status = status == BookingStatusConstants.Completed ? ShiftStatusConstants.Completed : ShiftStatusConstants.Filled, PostedTimestamp = start.AddDays(-3),
            RequiredCertifications = [CertificationConstants.Bls],
        };
        var booking = new Booking
        {
            ShiftId = shift.Id, ClinicianId = (clinician ?? _s.Nurse).Id, Status = status, BookedTimestamp = start.AddDays(-2), WorkerSource = source,
            SignedOffTimestamp = signedOff && status == BookingStatusConstants.Completed ? start.AddDays(1) : null,
        };
        _s.Context.Shift.Add(shift);
        _s.Context.Booking.Add(booking);
        await _s.Context.SaveChangesAsync();
        return booking;
    }

    private static string Text(RequestValidationException ex) => JsonSerializer.Serialize(ex.Errors);

    private static DateTime Day(int day) => new(2026, 10, day, 12, 0, 0, DateTimeKind.Utc);

    private async Task Settle(int secondsAfter)
    {
        _s.H.Clock.Set(Now.AddSeconds(secondsAfter));
        await _s.H.Create<PayAdvanceJob>().Process();
    }

    [Fact]
    public async Task TheSummary_CountsWorkedShiftsByPeriod_AndLeavesOutPoolWork()
    {
        await AddBooking(Day(14)); // this week (Mon 12 to Sun 18)
        await AddBooking(Day(6), incentive: 20m); // this month
        await AddBooking(new DateTime(2026, 3, 3, 12, 0, 0, DateTimeKind.Utc)); // this year
        await AddBooking(Day(15), source: WorkerSourceConstants.FacilityFloatPool); // the facility pays this one
        await AddBooking(Day(20), BookingStatusConstants.Confirmed); // upcoming
        _s.As(_s.NurseUser);

        var e = await Earnings.Get(_s.Nurse.Id);

        var week = e.Periods.Single(x => x.Period == "Week");
        var month = e.Periods.Single(x => x.Period == "Month");
        var year = e.Periods.Single(x => x.Period == "YearToDate");
        Assert.Equal((1, 11.5m, 690m), (week.Shifts, week.Hours, week.Pay));
        Assert.Equal((2, 23m, 1400m), (month.Shifts, month.Hours, month.Pay)); // 690 + 710
        Assert.Equal(3, year.Shifts);
        Assert.Equal((1, 690m), (e.UpcomingShifts, e.UpcomingPay));
        Assert.Equal(4, e.Lines.Count);
        Assert.Equal(EarningStatusConstants.Booked, e.Lines[0].Status); // upcoming first
        Assert.Equal(new LocalDate(2026, 10, 16), e.AsOf);
    }

    [Fact]
    public async Task InstantPay_OffersSeventyPercentOfSignedOffShifts_NotThoseUnsignedOrPaidByPayroll()
    {
        await AddBooking(Day(14)); // signed off: pay 690, limit 483
        await AddBooking(Day(13)); // signed off: limit 483
        await AddBooking(Day(15), signedOff: false); // worked, not signed off
        await AddBooking(Day(1)); // ended more than 14 days ago: payroll has paid it
        _s.As(_s.NurseUser);

        var pay = (await Earnings.Get(_s.Nurse.Id)).InstantPay;

        Assert.Equal(2, pay.EligibleShifts);
        Assert.Equal(1380m, pay.EligiblePay);
        Assert.Equal(966m, pay.MaxAdvance);
        Assert.Equal(2.99m, pay.Fee);
        Assert.Equal("Debit card ending 4242", pay.Destination);
    }

    [Fact]
    public async Task RequestingAnAdvance_TakesSeventyPercent_ChargesTheFlatFee_AndCannotBeRepeated()
    {
        var first = await AddBooking(Day(14));
        await AddBooking(Day(13));
        _s.As(_s.NurseUser);

        var advance = await Earnings.RequestAdvance(_s.Nurse.Id, new RequestPayAdvanceModel());

        Assert.Equal(966m, advance.Amount);
        Assert.Equal(2.99m, advance.Fee);
        Assert.Equal(963.01m, advance.NetAmount);
        Assert.Equal(PayAdvanceStatusConstants.Requested, advance.Status);
        Assert.Equal(2, advance.Shifts);

        var e = await Earnings.Get(_s.Nurse.Id);
        Assert.All(e.Lines, l => Assert.Equal(EarningStatusConstants.Advanced, l.Status));
        Assert.Equal(483m, e.Lines.First(l => l.BookingId == first.Id).AdvancedAmount);
        Assert.Equal(0, e.InstantPay.EligibleShifts);
        Assert.Single(e.Advances);

        var again = await Assert.ThrowsAsync<RequestValidationException>(() => Earnings.RequestAdvance(_s.Nurse.Id, new RequestPayAdvanceModel()));
        Assert.Contains("No shift is ready", Text(again));
        var named = await Assert.ThrowsAsync<RequestValidationException>(() => Earnings.RequestAdvance(_s.Nurse.Id, new RequestPayAdvanceModel { BookingIds = [first.Id] }));
        Assert.Contains("already taken pay early", Text(named));
    }

    [Fact]
    public async Task AShiftThatIsNotSignedOffOrNotWorked_CannotBeAdvanced()
    {
        var unsigned = await AddBooking(Day(15), signedOff: false);
        var upcoming = await AddBooking(Day(20), BookingStatusConstants.Confirmed);
        await AddBooking(Day(14));
        _s.As(_s.NurseUser);

        var a = await Assert.ThrowsAsync<RequestValidationException>(() => Earnings.RequestAdvance(_s.Nurse.Id, new RequestPayAdvanceModel { BookingIds = [unsigned.Id] }));
        Assert.Contains("has not signed off", Text(a));
        var b = await Assert.ThrowsAsync<RequestValidationException>(() => Earnings.RequestAdvance(_s.Nurse.Id, new RequestPayAdvanceModel { BookingIds = [upcoming.Id] }));
        Assert.Contains("has to be worked", Text(b));
        var c = await Assert.ThrowsAsync<RequestValidationException>(() => Earnings.RequestAdvance(_s.Nurse.Id, new RequestPayAdvanceModel { BookingIds = [Guid.NewGuid()] }));
        Assert.Contains("not yours", Text(c));
        Assert.Equal(0, await _s.Context.PayAdvance.CountAsync());
    }

    [Fact]
    public async Task AnAdvanceBelowTheMinimum_IsRefused()
    {
        // A short, low-paid shift: 1 hour at $60 is $60 of pay and $42 of advance, above the minimum; make it smaller with no incentive and a break.
        var booking = await AddBooking(Day(14));
        var shift = await _s.Context.Shift.FirstAsync(x => x.Id == booking.ShiftId);
        shift.EndTimestamp = shift.StartTimestamp.AddMinutes(40);
        shift.UnpaidBreakMinutes = 30; // 10 minutes of pay: $10 pay, $7 advance
        await _s.Context.SaveChangesAsync();
        _s.As(_s.NurseUser);

        var ex = await Assert.ThrowsAsync<RequestValidationException>(() => Earnings.RequestAdvance(_s.Nurse.Id, new RequestPayAdvanceModel()));

        Assert.Contains("starts at", Text(ex));
    }

    [Fact]
    public async Task TheJob_PaysARequestedAdvanceWithinAMinute_AndTellsTheClinician()
    {
        await AddBooking(Day(14));
        _s.As(_s.NurseUser);
        var advance = await Earnings.RequestAdvance(_s.Nurse.Id, new RequestPayAdvanceModel());

        await Settle(5);
        Assert.Equal(PayAdvanceStatusConstants.Requested, (await _s.Context.PayAdvance.AsNoTracking().SingleAsync()).Status); // too soon to have been paid

        await Settle(30);
        var paid = await _s.Context.PayAdvance.AsNoTracking().SingleAsync();
        Assert.Equal(PayAdvanceStatusConstants.Paid, paid.Status);
        Assert.NotNull(paid.PaidTimestamp);
        Assert.StartsWith("po_", paid.ProviderReference);
        var log = await _s.Context.NotificationLog.AsNoTracking().Where(x => x.Kind == NotificationKindConstants.PayAdvancePaid && x.Channel == NotificationChannelConstants.Log).ToListAsync();
        Assert.Equal(_s.Nurse.Id, Assert.Single(log).ClinicianId);

        await Settle(60); // running it again changes nothing
        Assert.Equal(1, await _s.Context.NotificationLog.CountAsync(x => x.Kind == NotificationKindConstants.PayAdvancePaid && x.Channel == NotificationChannelConstants.Log));
        Assert.Equal(advance.PayAdvanceId, paid.Id);
    }

    [Fact]
    public async Task ARefusedPayout_FailsTheAdvance_AndFreesTheShifts()
    {
        var clinician = await _s.Context.Clinician.FirstAsync(x => x.Id == _s.Nurse.Id);
        clinician.PayoutDestination = "Debit card ending 0000";
        await _s.Context.SaveChangesAsync();
        await AddBooking(Day(14));
        _s.As(_s.NurseUser);
        await Earnings.RequestAdvance(_s.Nurse.Id, new RequestPayAdvanceModel());

        await Settle(30);

        Assert.Equal(PayAdvanceStatusConstants.Failed, (await _s.Context.PayAdvance.AsNoTracking().SingleAsync()).Status);
        Assert.Equal(0, await _s.Context.PayAdvanceBooking.CountAsync());
        var e = await Earnings.Get(_s.Nurse.Id);
        Assert.Equal(1, e.InstantPay.EligibleShifts);
    }

    [Fact]
    public async Task AClinician_SeesOnlyTheirOwn_AndAgencyStaffReadAnyones()
    {
        var (other, otherUser) = _s.AddNurse("Olive", "Other");
        _s.As(otherUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => Earnings.Get(_s.Nurse.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => Earnings.RequestAdvance(_s.Nurse.Id, new RequestPayAdvanceModel()));

        _s.As(_s.Admin);
        Assert.Equal(_s.Nurse.Id, (await Earnings.Get(_s.Nurse.Id)).ClinicianId);
        Assert.NotEqual(other.Id, _s.Nurse.Id);
    }
}
