using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Report.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Services;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Who sees what, and the facts the analytics need written when shifts are posted, viewed and booked.</summary>
public class AnalyticsServiceTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private IAnalyticsService Analytics => _s.H.Get<IAnalyticsService>();

    private static AnalyticsFilterModel Period(Guid? facilityId = null, AnalyticsGroupByConstants? by = null)
        => new() { From = new LocalDate(2026, 10, 1), To = new LocalDate(2026, 10, 31), FacilityId = facilityId, GroupBy = by };

    private async Task<Shift> AddShift(Facility facility, FacilityUnit unit, ShiftStatusConstants status, DateTime startUtc, decimal incentive = 0m)
    {
        var shift = new Shift
        {
            FacilityId = facility.Id, FacilityUnitId = unit.Id, Discipline = DisciplineConstants.RegisteredNurse, StartTimestamp = startUtc, EndTimestamp = startUtc.AddHours(12),
            TimeZoneId = facility.TimeZoneId, ShiftType = ShiftTypeConstants.Day, UnpaidBreakMinutes = 30, BillRate = 100m, PayRate = 60m, IncentiveAmount = incentive,
            Status = status, PostedTimestamp = startUtc.AddDays(-3), RequiredCertifications = [CertificationConstants.Bls],
        };
        _s.Context.Shift.Add(shift);
        await _s.Context.SaveChangesAsync();
        return shift;
    }

    private async Task<(Facility Facility, FacilityUnit Unit)> OtherFacility()
    {
        var facility = new Facility { Name = "Other Hospital", TimeZoneId = "America/Denver", State = "CO", Latitude = 39.7, Longitude = -105.0 };
        _s.Context.Facility.Add(facility);
        var unit = new FacilityUnit { FacilityId = facility.Id, Name = "ICU", UnitType = UnitTypeConstants.Icu };
        _s.Context.FacilityUnit.Add(unit);
        await _s.Context.SaveChangesAsync();
        return (facility, unit);
    }

    [Fact]
    public async Task AdminSeesPayCostAndMargin_ASchedulerAndAFacilityManagerDoNot()
    {
        await AddShift(_s.Facility, _s.Icu, ShiftStatusConstants.Completed, new DateTime(2026, 10, 5, 13, 0, 0, DateTimeKind.Utc));

        _s.As(_s.Admin);
        var admin = await Analytics.GetFinancials(Period());
        _s.As(_s.Scheduler);
        var scheduler = await Analytics.GetFinancials(Period());
        _s.As(_s.FacilityManager);
        var manager = await Analytics.GetFinancials(Period());

        Assert.Equal(1150m, admin.Totals.Revenue);
        Assert.Equal(690m, admin.Totals.PayCost);
        Assert.Equal(460m, admin.Totals.GrossMargin);
        Assert.Equal(1150m, scheduler.Totals.Revenue);
        Assert.Null(scheduler.Totals.PayCost);
        Assert.Null(scheduler.Totals.GrossMargin);
        Assert.Equal(1150m, manager.Totals.Revenue);
        Assert.Null(manager.Totals.PayCost);
        Assert.Null(manager.Totals.GrossMargin);
        Assert.Null(manager.Totals.MarginPercent);
    }

    [Fact]
    public async Task AClinician_IsForbidden_EverywhereInAnalytics()
    {
        _s.As(_s.NurseUser);

        await Assert.ThrowsAsync<ForbiddenException>(() => Analytics.GetFinancials(Period()));
        await Assert.ThrowsAsync<ForbiddenException>(() => Analytics.GetFillRate(Period()));
        await Assert.ThrowsAsync<ForbiddenException>(() => Analytics.GetTimeToFill(Period()));
        await Assert.ThrowsAsync<ForbiddenException>(() => Analytics.GetIncentiveEffect(Period()));
        await Assert.ThrowsAsync<ForbiddenException>(() => Analytics.GetReliability(Period()));
        await Assert.ThrowsAsync<ForbiddenException>(() => Analytics.GetUnmetDemand(Period()));
        await Assert.ThrowsAsync<ForbiddenException>(() => Analytics.GetSupplyDepth(Period()));
        await Assert.ThrowsAsync<ForbiddenException>(() => Analytics.GetOfferFunnel(Period()));
        await Assert.ThrowsAsync<ForbiddenException>(() => Analytics.GetEscalationFill(Period()));
        await Assert.ThrowsAsync<ForbiddenException>(() => Analytics.GetClinicianPool(Period()));
    }

    [Fact]
    public async Task AFacilityManager_OnlyEverGetsTheirOwnFacility_AndAnotherFacilityIsA404()
    {
        var (other, otherUnit) = await OtherFacility();
        await AddShift(_s.Facility, _s.Icu, ShiftStatusConstants.Completed, new DateTime(2026, 10, 5, 13, 0, 0, DateTimeKind.Utc));
        await AddShift(other, otherUnit, ShiftStatusConstants.Completed, new DateTime(2026, 10, 6, 13, 0, 0, DateTimeKind.Utc));
        await AddShift(other, otherUnit, ShiftStatusConstants.Unfilled, new DateTime(2026, 10, 7, 13, 0, 0, DateTimeKind.Utc));

        _s.As(_s.FacilityManager);
        var own = await Analytics.GetFillRate(Period());
        var named = await Analytics.GetFillRate(Period(_s.Facility.Id));

        Assert.Single(own.Rows);
        Assert.Equal("General Hospital", own.Rows[0].Label);
        Assert.Equal(1, own.Totals.Posted);
        Assert.Equal(1, named.Totals.Posted);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Analytics.GetFillRate(Period(other.Id)));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Analytics.GetFinancials(Period(other.Id)));

        _s.As(_s.Admin);
        Assert.Equal(3, (await Analytics.GetFillRate(Period())).Totals.Posted);
        Assert.Equal(2, (await Analytics.GetFillRate(Period(other.Id))).Totals.Posted);
    }

    [Fact]
    public async Task AFacilityUser_CannotAskForReliabilityByClinician_ButGetsItByFacility()
    {
        _s.As(_s.FacilityManager);

        await Assert.ThrowsAsync<ForbiddenException>(() => Analytics.GetReliability(Period(by: AnalyticsGroupByConstants.Clinician)));
        Assert.NotNull(await Analytics.GetReliability(Period(by: AnalyticsGroupByConstants.Facility)));
    }

    [Fact]
    public async Task ThePeriod_IsCutOnFacilityLocalDates_PerZone()
    {
        var (denver, denverUnit) = await OtherFacility();
        // 02:00 UTC on 1 November is 20:00 on 31 October in Denver (still October) and 21:00 in Chicago.
        await AddShift(denver, denverUnit, ShiftStatusConstants.Completed, new DateTime(2026, 11, 1, 2, 0, 0, DateTimeKind.Utc));
        await AddShift(_s.Facility, _s.Icu, ShiftStatusConstants.Completed, new DateTime(2026, 11, 1, 6, 0, 0, DateTimeKind.Utc));   // 01:00 on 1 November in Chicago: November

        _s.As(_s.Admin);
        var report = await Analytics.GetFillRate(Period());

        Assert.Equal(1, report.Totals.Posted);
        Assert.Equal("Other Hospital", report.Rows.Single().Label);
    }

    [Fact]
    public async Task APeriodThatEndsBeforeItStarts_Or_IsLongerThanAYear_IsRejected()
    {
        _s.As(_s.Admin);

        await Assert.ThrowsAsync<RequestValidationException>(() => Analytics.GetFillRate(new AnalyticsFilterModel { From = new LocalDate(2026, 10, 5), To = new LocalDate(2026, 10, 1) }));
        await Assert.ThrowsAsync<RequestValidationException>(() => Analytics.GetFillRate(new AnalyticsFilterModel { From = new LocalDate(2024, 1, 1), To = new LocalDate(2026, 10, 1) }));
    }

    [Fact]
    public async Task TheOldFillRateEndpoint_GivesTheSameNumbersAsTheAnalyticsOne()
    {
        await AddShift(_s.Facility, _s.Icu, ShiftStatusConstants.Completed, new DateTime(2026, 10, 5, 13, 0, 0, DateTimeKind.Utc));
        await AddShift(_s.Facility, _s.Icu, ShiftStatusConstants.Unfilled, new DateTime(2026, 10, 6, 13, 0, 0, DateTimeKind.Utc));
        await AddShift(_s.Facility, _s.Icu, ShiftStatusConstants.Unfilled, new DateTime(2026, 10, 7, 13, 0, 0, DateTimeKind.Utc));
        _s.As(_s.Admin);

        var old = await _s.H.Get<IReportService>().ListFillRates(new LocalDate(2026, 10, 1), new LocalDate(2026, 10, 31));
        var report = await Analytics.GetFillRate(Period());

        Assert.Equal(report.Rows[0].FillRatePercent, old.Single().FillRatePercent);
        Assert.Equal(33.3m, old.Single().FillRatePercent);
        Assert.Equal(3, old.Single().Posted);
    }

    [Fact]
    public async Task Posting_RecordsHowManyCliniciansCouldTakeTheShift_OnceOnly()
    {
        _s.AddNurse("Dana", "Second");
        var shiftId = await _s.PostShift();

        var posted = await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId);
        Assert.Equal(2, posted.EligibleCountAtPost);

        // A richer incentive re-offers the shift; the count at posting stays what it was.
        _s.AddNurse("Eli", "Third");
        _s.As(_s.FacilityManager);
        await _s.H.Get<IShiftService>().AddIncentive(shiftId, new Features.Shift.Models.AddIncentiveModel { IncentiveAmount = 20m, IncentiveNote = "Short notice" });
        Assert.Equal(2, (await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).EligibleCountAtPost);
    }

    [Fact]
    public async Task FilledTimestamp_IsTheFirstBooking_EvenWhenThatClinicianCancelsAndAnotherIsBooked()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        var (_, second) = _s.AddNurse("Dana", "Second");

        _s.H.Clock.Set(ServiceHarness.Now.AddHours(1));
        _s.As(_s.NurseUser);
        var first = await _s.H.Get<IBookingService>().Claim(shiftId);
        await _s.H.Get<IBookingService>().CancelByClinician(first.BookingId, new CancelBookingModel { Reason = CancellationReasonConstants.ClinicianUnavailable });

        _s.H.Clock.Set(ServiceHarness.Now.AddHours(30));
        _s.As(second);
        await _s.H.Get<IBookingService>().Claim(shiftId);

        var shift = await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId);
        Assert.Equal(ServiceHarness.Now.AddHours(1), shift.FilledTimestamp);

        _s.As(_s.Admin);
        var report = await Analytics.GetTimeToFill(new AnalyticsFilterModel { From = new LocalDate(2026, 10, 1), To = new LocalDate(2026, 10, 31) });
        Assert.Equal(1, report.Overall.Count);
        Assert.Equal(1m, report.Overall.MedianHours);       // posted at 12:00 on the 14th, first booked at 13:00
    }

    [Fact]
    public async Task OpeningAShift_IsRecordedOncePerClinicianAndDay_AndFeedsTheOfferFunnel()
    {
        var shiftId = await _s.PostShift();
        _s.As(_s.NurseUser);

        await _s.H.Get<IShiftService>().Get(shiftId);
        await _s.H.Get<IShiftService>().Get(shiftId);
        Assert.Equal(1, await _s.Context.ShiftView.CountAsync());

        _s.H.Clock.Set(ServiceHarness.Now.AddDays(1));
        await _s.H.Get<IShiftService>().Get(shiftId);
        Assert.Equal(2, await _s.Context.ShiftView.CountAsync());

        _s.As(_s.Admin);
        var funnel = await Analytics.GetOfferFunnel(new AnalyticsFilterModel { From = new LocalDate(2026, 10, 1), To = new LocalDate(2026, 10, 31) });
        Assert.Equal(1, funnel.Totals.Offered);
        Assert.Equal(1, funnel.Totals.Viewed);
        Assert.Equal(0, funnel.Totals.Acted);
    }

    [Fact]
    public async Task SupplyDepth_FlagsOpenFutureShiftsWithFewerThanThreeEligibleClinicians()
    {
        var thin = await _s.PostShift();
        _s.As(_s.Admin);

        var report = await Analytics.GetSupplyDepth(Period());

        Assert.Equal(1, report.OpenShiftsChecked);
        Assert.Equal(thin, report.Thin.Single().ShiftId);
        Assert.Equal(1, report.Thin.Single().EligibleCount);

        _s.AddNurse("Dana", "Second");
        _s.AddNurse("Eli", "Third");
        Assert.Empty((await Analytics.GetSupplyDepth(Period())).Thin);
    }
}
