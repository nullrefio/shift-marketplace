using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Each metric on a hand-built data set. No database; the facts are plain values.</summary>
public class AnalyticsCalculatorTests
{
    private static readonly DateTime Monday = new(2026, 10, 12, 12, 0, 0, DateTimeKind.Utc);

    private static ShiftFact Shift(ShiftStatusConstants status, Action<ShiftFactBuilder>? configure = null)
    {
        var b = new ShiftFactBuilder { Status = status };
        configure?.Invoke(b);
        return b.Build();
    }

    private sealed class ShiftFactBuilder
    {
        public ShiftStatusConstants Status;
        public DateTime Start = Monday.AddDays(2);
        public double Hours = 12;
        public int Break = 30;
        public decimal Bill = 100m;
        public decimal Pay = 60m;
        public decimal Incentive;
        public decimal Fees;
        public decimal? SignedOff;
        public double? PostedHoursBefore = 72;
        public double? FilledHoursAfterPost;
        public CancellationReasonConstants? Reason;
        public int? Eligible;
        public ShiftTypeConstants Type = ShiftTypeConstants.Day;
        public UnitTypeConstants Unit = UnitTypeConstants.Icu;
        public DisciplineConstants Discipline = DisciplineConstants.RegisteredNurse;
        public Guid FacilityId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        public string FacilityName = "North";
        public LocalDate? Date;

        public ShiftFact Build() => new()
        {
            ShiftId = Guid.NewGuid(), FacilityId = FacilityId, FacilityName = FacilityName, Discipline = Discipline, UnitType = Unit, ShiftType = Type,
            LocalDate = Date ?? LocalDate.FromDateTime(Start), StartUtc = Start, EndUtc = Start.AddHours(Hours), UnpaidBreakMinutes = Break,
            BillRate = Bill, PayRate = Pay, IncentiveAmount = Incentive, Status = Status, CancellationReason = Reason,
            PostedUtc = PostedHoursBefore is null ? null : Start.AddHours(-PostedHoursBefore.Value),
            FilledUtc = FilledHoursAfterPost is null || PostedHoursBefore is null ? null : Start.AddHours(-PostedHoursBefore.Value + FilledHoursAfterPost.Value),
            EligibleCountAtPost = Eligible, CancellationFees = Fees, SignedOffHours = SignedOff,
        };
    }

    [Fact]
    public void Financials_RevenueAndPayCost_UseBilledHours_AndTheIncentivePassesThrough()
    {
        // 12 hours less a 30 minute break is 11.5 billed hours: revenue 100 x 11.5 + 20 incentive; pay 60 x 11.5 + the same 20.
        var row = FinancialCalculator.Summarise("All", "All", [Shift(ShiftStatusConstants.Completed, b => b.Incentive = 20m)], includeMargin: true);

        Assert.Equal(1170m, row.Revenue);
        Assert.Equal(710m, row.PayCost);
        Assert.Equal(460m, row.GrossMargin);      // 11.5 x 40: the incentive is in revenue and pay cost, not in margin
        Assert.Equal(39.3m, row.MarginPercent);
        Assert.Equal(20m, row.IncentiveSpend);
        Assert.Equal(11.5m, row.BilledHours);
    }

    [Fact]
    public void Financials_CancellationFees_AreRevenue_OnAnyShiftStatus_AndOnlyWorkedShiftsEarnBilledRevenue()
    {
        var shifts = new[]
        {
            Shift(ShiftStatusConstants.Completed),
            Shift(ShiftStatusConstants.Cancelled, b => b.Fees = 150m),
            Shift(ShiftStatusConstants.Filled),
        };

        var row = FinancialCalculator.Summarise("All", "All", shifts, includeMargin: true);

        Assert.Equal(1150m + 150m, row.Revenue);
        Assert.Equal(150m, row.CancellationFeeRevenue);
        Assert.Equal(1, row.ShiftsWorked);
        Assert.Equal(690m, row.PayCost);
    }

    [Fact]
    public void Financials_SignedOffHours_ReplaceTheScheduledHours()
    {
        var row = FinancialCalculator.Summarise("All", "All", [Shift(ShiftStatusConstants.Completed, b => b.SignedOff = 13m)], includeMargin: true);

        Assert.Equal(1300m, row.Revenue);
        Assert.Equal(13m, row.BilledHours);
    }

    [Fact]
    public void Financials_AnOvernightShiftAcrossTheSpringForwardChange_BillsTheRealElapsedHours()
    {
        // Denver, Saturday 7 March 2026 19:00 MST to Sunday 8 March 07:00 MDT: the clocks skipped an hour, so it is 11 hours, not 12.
        var zone = DateTimeZoneProviders.Tzdb["America/Denver"];
        var start = new LocalDateTime(2026, 3, 7, 19, 0).InZoneStrictly(zone).ToDateTimeUtc();
        var end = new LocalDateTime(2026, 3, 8, 7, 0).InZoneStrictly(zone).ToDateTimeUtc();
        var shift = Shift(ShiftStatusConstants.Completed, b => { b.Start = DateTime.SpecifyKind(start, DateTimeKind.Utc); b.Hours = (end - start).TotalHours; b.Date = new LocalDate(2026, 3, 7); b.Type = ShiftTypeConstants.Night; });

        var row = FinancialCalculator.Summarise("All", "All", [shift], includeMargin: false);

        Assert.Equal(11m, shift.GrossHours);
        Assert.Equal(10.5m, shift.ScheduledHours);
        Assert.Equal(1050m, row.Revenue);
        Assert.Equal(new LocalDate(2026, 3, 7), shift.LocalDate);       // it belongs to the Saturday, where it started
        Assert.Equal(DayOfWeekConstants.Saturday, shift.DayOfWeek);
    }

    [Fact]
    public void Financials_WithoutMarginAccess_LeavesPayCostAndMarginOut()
    {
        var row = FinancialCalculator.Summarise("All", "All", [Shift(ShiftStatusConstants.Completed)], includeMargin: false);

        Assert.Equal(1150m, row.Revenue);
        Assert.Null(row.PayCost);
        Assert.Null(row.GrossMargin);
        Assert.Null(row.MarginPercent);
    }

    [Fact]
    public void MissedRevenue_CountsUnfilledShifts_AndShiftsCancelledBecauseTheyWereNotFilled_AtBillRateOnScheduledHours()
    {
        var shifts = new[]
        {
            Shift(ShiftStatusConstants.Unfilled),                                                                   // 100 x 12
            Shift(ShiftStatusConstants.Cancelled, b => b.Reason = CancellationReasonConstants.Unfilled),           // 100 x 12
            Shift(ShiftStatusConstants.Cancelled, b => b.Reason = CancellationReasonConstants.FacilityCensusLow),  // not missed: census fell
            Shift(ShiftStatusConstants.Completed),
        };

        var row = FinancialCalculator.Summarise("All", "All", shifts, includeMargin: false);

        Assert.Equal(2400m, row.MissedRevenue);
        Assert.Equal(2, row.MissedShifts);
    }

    [Fact]
    public void Financials_GroupByMonth_UsesTheFacilityLocalMonth()
    {
        var late = Shift(ShiftStatusConstants.Completed, b => { b.Start = new DateTime(2026, 11, 1, 3, 0, 0, DateTimeKind.Utc); b.Date = new LocalDate(2026, 10, 31); });
        var next = Shift(ShiftStatusConstants.Completed, b => b.Start = new DateTime(2026, 11, 5, 15, 0, 0, DateTimeKind.Utc));

        var report = FinancialCalculator.Report([late, next], AnalyticsGroupByConstants.Month, includeMargin: false);

        Assert.Equal(["2026-10", "2026-11"], report.Rows.Select(x => x.Key));
        Assert.Equal("Oct 2026", report.Rows[0].Label);
    }

    [Fact]
    public void FillRate_IsFilledOverFilledPlusUnfilled_AndLeavesOpenAndCancelledOut()
    {
        var shifts = new[]
        {
            Shift(ShiftStatusConstants.Completed), Shift(ShiftStatusConstants.Filled), Shift(ShiftStatusConstants.InProgress),
            Shift(ShiftStatusConstants.Unfilled), Shift(ShiftStatusConstants.Open), Shift(ShiftStatusConstants.Cancelled),
        };

        var row = FillRateCalculator.Summarise("All", "All", shifts);

        Assert.Equal(75m, row.FillRatePercent);
        Assert.Equal(6, row.Posted);
        Assert.Equal(1, row.Open);
        Assert.Equal(1, row.Cancelled);
    }

    [Fact]
    public void FillRate_NothingSettled_IsNull()
        => Assert.Null(FillRateCalculator.Summarise("All", "All", [Shift(ShiftStatusConstants.Open)]).FillRatePercent);

    [Fact]
    public void FillRate_ByLeadTime_BucketsStartMinusPosted()
    {
        var shifts = new[]
        {
            Shift(ShiftStatusConstants.Completed, b => b.PostedHoursBefore = 5),        // under 24 h
            Shift(ShiftStatusConstants.Completed, b => b.PostedHoursBefore = 48),       // 1 to 3 days
            Shift(ShiftStatusConstants.Unfilled, b => b.PostedHoursBefore = 100),       // 3 to 7 days
            Shift(ShiftStatusConstants.Completed, b => b.PostedHoursBefore = 200),      // over 7 days
        };

        var rows = FillRateCalculator.Report(shifts, AnalyticsGroupByConstants.LeadTime).Rows;

        Assert.Equal(["UnderOneDay", "OneToThreeDays", "ThreeToSevenDays", "OverSevenDays"], rows.Select(x => x.Key));
        Assert.Equal(0m, rows[2].FillRatePercent);
    }

    [Fact]
    public void TimeToFill_Percentiles_AndHistogram_AreOverShiftsThatWereBooked()
    {
        var shifts = new[] { 2, 4, 6, 8, 10 }.Select(h => Shift(ShiftStatusConstants.Completed, b => b.FilledHoursAfterPost = h)).ToList();
        shifts.Add(Shift(ShiftStatusConstants.Unfilled));       // never booked: no time to fill

        var distribution = TimeToFillCalculator.Distribution("All", "All", shifts);

        Assert.Equal(5, distribution.Count);
        Assert.Equal(6m, distribution.MedianHours);
        Assert.Equal(8m, distribution.P75Hours);
        Assert.Equal(9.2m, distribution.P90Hours);
        Assert.Equal(5, distribution.Histogram.Sum(x => x.Count));
        Assert.Equal(1, distribution.Histogram.Single(x => x.Label == "1 to 4 hours").Count);   // the 2 h shift
        Assert.Equal(4, distribution.Histogram.Single(x => x.Label == "4 to 12 hours").Count);   // 4, 6, 8 and 10 hours
    }

    [Fact]
    public void IncentiveEffect_ComparesWithAndWithout_WithinTheSameLeadTimeBucket()
    {
        var shifts = new List<ShiftFact>
        {
            // under 24 h with an incentive: 2 of 2 filled, in 1 and 3 hours
            Shift(ShiftStatusConstants.Completed, b => { b.PostedHoursBefore = 10; b.Incentive = 15m; b.FilledHoursAfterPost = 1; }),
            Shift(ShiftStatusConstants.Completed, b => { b.PostedHoursBefore = 10; b.Incentive = 15m; b.FilledHoursAfterPost = 3; }),
            // under 24 h without: 1 of 4 filled
            Shift(ShiftStatusConstants.Completed, b => { b.PostedHoursBefore = 10; b.FilledHoursAfterPost = 8; }),
            Shift(ShiftStatusConstants.Unfilled, b => b.PostedHoursBefore = 10),
            Shift(ShiftStatusConstants.Unfilled, b => b.PostedHoursBefore = 10),
            Shift(ShiftStatusConstants.Unfilled, b => b.PostedHoursBefore = 10),
            // a week out, no incentive: must not leak into the under-24-hour comparison
            Shift(ShiftStatusConstants.Completed, b => { b.PostedHoursBefore = 200; b.FilledHoursAfterPost = 2; }),
        };

        var overall = IncentiveEffectCalculator.Report(shifts, null).Overall;

        var rush = overall.Single(x => x.LeadTime == LeadTimeBucketConstants.UnderOneDay);
        Assert.Equal(100m, rush.WithIncentive.FillRatePercent);
        Assert.Equal(2m, rush.WithIncentive.MedianHoursToFill);
        Assert.Equal(25m, rush.WithoutIncentive.FillRatePercent);
        Assert.Equal(4, rush.WithoutIncentive.Shifts);
        Assert.Equal(0, overall.Single(x => x.LeadTime == LeadTimeBucketConstants.OverSevenDays).WithIncentive.Shifts);
    }

    private static BookingFact Booking(BookingStatusConstants status, Action<BookingFactInit>? configure = null)
    {
        var i = new BookingFactInit { Status = status };
        configure?.Invoke(i);
        var start = Monday;
        return new BookingFact
        {
            BookingId = Guid.NewGuid(), ShiftId = Guid.NewGuid(), ClinicianId = i.Clinician, ClinicianName = i.Name, Discipline = DisciplineConstants.RegisteredNurse,
            FacilityId = Guid.Parse("00000000-0000-0000-0000-000000000001"), FacilityName = "North", Status = status,
            ShiftStartUtc = start, ShiftEndUtc = start.AddHours(12), BillRate = 100m,
            CheckInUtc = i.CheckInMinutes is null ? null : start.AddMinutes(i.CheckInMinutes.Value),
            CancelledUtc = i.CancelHoursBefore is null ? null : start.AddHours(-i.CancelHoursBefore.Value),
            ClinicianCancelWindowHours = 24, LateCheckInGraceMinutes = 15,
        };
    }

    private sealed class BookingFactInit
    {
        public BookingStatusConstants Status;
        public Guid Clinician = Guid.Parse("00000000-0000-0000-0000-0000000000aa");
        public string Name = "Casey Nurse";
        public int? CheckInMinutes;
        public double? CancelHoursBefore;
    }

    [Fact]
    public void Reliability_Rates_AreOverBookingsThatCameDue_AndFacilityCancellationsAreNotCounted()
    {
        var bookings = new[]
        {
            Booking(BookingStatusConstants.Completed, b => b.CheckInMinutes = -10),
            Booking(BookingStatusConstants.Completed, b => b.CheckInMinutes = 30),        // after the 15 minute grace: late
            Booking(BookingStatusConstants.Completed, b => b.CheckInMinutes = 15),        // exactly on the grace: not late
            Booking(BookingStatusConstants.NoShow),
            Booking(BookingStatusConstants.CancelledByClinician, b => b.CancelHoursBefore = 6),    // inside the 24 h window
            Booking(BookingStatusConstants.CancelledByClinician, b => b.CancelHoursBefore = 72),   // early enough
            Booking(BookingStatusConstants.CancelledByFacility),
            Booking(BookingStatusConstants.Confirmed),
        };

        var row = ReliabilityCalculator.Summarise("All", "All", bookings);

        Assert.Equal(6, row.Bookings);
        Assert.Equal(1, row.NoShows);
        Assert.Equal(16.7m, row.NoShowPercent);
        Assert.Equal(1, row.LateCancels);
        Assert.Equal(1, row.LateCheckIns);
        Assert.Equal(33.3m, row.LateCheckInPercent);        // 1 of the 3 shifts that were worked
        Assert.Equal(1200m, row.RevenueLostToNoShows);
    }

    [Fact]
    public void Reliability_ByClinician_ListsTheWorstFirst()
    {
        var careless = Guid.Parse("00000000-0000-0000-0000-0000000000bb");
        var bookings = new[]
        {
            Booking(BookingStatusConstants.Completed, b => b.CheckInMinutes = -5),
            Booking(BookingStatusConstants.NoShow, b => { b.Clinician = careless; b.Name = "Pat Careless"; }),
        };

        var rows = ReliabilityCalculator.Report(bookings, AnalyticsGroupByConstants.Clinician).Rows;

        Assert.Equal("Pat Careless", rows[0].Label);
    }

    [Fact]
    public void UnmetDemand_GroupsMissedShifts_ByUnitTypeDayAndShiftType()
    {
        var saturday = new DateTime(2026, 10, 17, 3, 0, 0, DateTimeKind.Utc);
        var shifts = new[]
        {
            Shift(ShiftStatusConstants.Unfilled, b => { b.Start = saturday; b.Date = new LocalDate(2026, 10, 16); b.Type = ShiftTypeConstants.Night; }),    // a Friday night in local time
            Shift(ShiftStatusConstants.Unfilled, b => { b.Start = saturday; b.Date = new LocalDate(2026, 10, 16); b.Type = ShiftTypeConstants.Night; }),
            Shift(ShiftStatusConstants.Cancelled, b => { b.Reason = CancellationReasonConstants.Unfilled; b.Unit = UnitTypeConstants.Er; }),
            Shift(ShiftStatusConstants.Completed),
        };

        var report = UnmetDemandCalculator.Report(shifts);

        Assert.Equal(3, report.TotalUnfilled);
        Assert.Equal(3600m, report.TotalMissedRevenue);
        var friday = report.Cells.Single(x => x.UnitType == UnitTypeConstants.Icu);
        Assert.Equal(DayOfWeekConstants.Friday, friday.DayOfWeek);
        Assert.Equal(2, friday.Unfilled);
        Assert.Equal(2400m, friday.MissedRevenue);
    }

    [Fact]
    public void SupplyDepth_History_GroupsByEligibleCountAtPost_AndSkipsShiftsWithNoRecordedCount()
    {
        var shifts = new[]
        {
            Shift(ShiftStatusConstants.Unfilled, b => b.Eligible = 0),
            Shift(ShiftStatusConstants.Unfilled, b => b.Eligible = 2),
            Shift(ShiftStatusConstants.Completed, b => b.Eligible = 2),
            Shift(ShiftStatusConstants.Completed, b => b.Eligible = 12),
            Shift(ShiftStatusConstants.Completed),                          // posted before the count was recorded
            Shift(ShiftStatusConstants.Open, b => b.Eligible = 4),          // not settled
        };

        var buckets = SupplyDepthCalculator.History(shifts);

        Assert.Equal(1, buckets.Single(x => x.Label == "None").Shifts);
        Assert.Equal(50m, buckets.Single(x => x.Label == "1 to 2").FillRatePercent);
        Assert.Equal(1, buckets.Single(x => x.Label == "More than 10").Filled);
        Assert.Equal(0, buckets.Single(x => x.Label == "3 to 5").Shifts);
    }

    [Fact]
    public void OfferFunnel_EveryStepIsASubsetOfTheOneBefore_AndActingCountsAsLooking()
    {
        var facility = Guid.NewGuid();
        OfferFact Offer(bool viewed, bool acted, bool booked, bool worked, NotificationChannelConstants channel = NotificationChannelConstants.Push, Guid? clinician = null, Guid? shift = null)
            => new(shift ?? Guid.NewGuid(), clinician ?? Guid.NewGuid(), facility, "North", DisciplineConstants.RegisteredNurse, channel, viewed, acted, booked, worked);

        var sameShift = Guid.NewGuid();
        var sameClinician = Guid.NewGuid();
        var offers = new[]
        {
            Offer(false, false, false, false),
            Offer(true, false, false, false),
            Offer(true, true, false, false),                   // requested, declined
            Offer(false, true, true, true),                    // claimed without a recorded view: still counts as having looked
            Offer(true, true, true, false, clinician: sameClinician, shift: sameShift),
            Offer(true, true, true, false, NotificationChannelConstants.Email, sameClinician, sameShift),     // the same pair on a second channel
        };

        var funnel = OfferFunnelCalculator.Report(offers, null);

        Assert.Equal([5, 4, 3, 2, 1], [funnel.Totals.Offered, funnel.Totals.Viewed, funnel.Totals.Acted, funnel.Totals.Booked, funnel.Totals.Worked]);
        Assert.Equal(6, OfferFunnelCalculator.Report(offers, AnalyticsGroupByConstants.Channel).Rows.Sum(x => x.Offered));
    }

    [Fact]
    public void ClinicianPool_ActiveNewLapsed_Utilisation_AndRepeat()
    {
        var asOf = new DateTime(2026, 10, 31, 0, 0, 0, DateTimeKind.Utc);
        var north = Guid.NewGuid();
        var south = Guid.NewGuid();
        WorkedShiftFact W(Guid facility, int daysAgo, decimal hours = 12m) => new(facility, asOf.AddDays(-daysAgo), hours);
        var clinicians = new[]
        {
            new PoolClinicianFact(Guid.NewGuid(), DisciplineConstants.RegisteredNurse, 36m, [W(north, 100), W(north, 10), W(south, 5)]),   // active, not new; repeats at north
            new PoolClinicianFact(Guid.NewGuid(), DisciplineConstants.RegisteredNurse, 36m, [W(north, 3)]),                                  // active and new
            new PoolClinicianFact(Guid.NewGuid(), DisciplineConstants.RegisteredNurse, 36m, [W(north, 60)]),                                 // lapsed
            new PoolClinicianFact(Guid.NewGuid(), DisciplineConstants.RegisteredNurse, 36m, []),                                             // on the books, never worked
        };

        var row = ClinicianPoolCalculator.Summarise("All", "All", clinicians, asOf, asOf.AddDays(-30));

        Assert.Equal(4, row.Clinicians);
        Assert.Equal(2, row.Active);
        Assert.Equal(1, row.New);
        Assert.Equal(1, row.Lapsed);
        Assert.Equal(5.8m, row.UtilisationPercent);         // 36 h worked of 4 x 36 x 30/7 = 617 h available
        Assert.Equal(33.3m, row.RepeatPercent);             // of 3 shifts in the last 30 days, one went to someone who had worked there before
    }
}
