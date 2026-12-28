using Nullref.Common.ModelBases.Exceptions;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>The internal float pool (decision P7, P8, step 32). The scenario shift starts 2026-10-20 at 12:00 UTC.</summary>
public class FloatPoolTests : IDisposable
{
    private static readonly DateTime Posted = new(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc);
    private readonly Scenario _s = new();
    private readonly Clinician _agencyNurse;
    private readonly AppUser _agencyUser;

    public FloatPoolTests()
    {
        _s.H.Clock.Set(Posted);
        (_agencyNurse, _agencyUser) = _s.AddNurse("Alma", "Agency");
    }

    public void Dispose() => _s.Dispose();

    private IFloatPoolService Pool => _s.H.Get<IFloatPoolService>();

    private async Task AddToPool(Clinician clinician, List<Guid>? units = null)
    {
        _s.As(_s.FacilityManager);
        await Pool.Add(_s.Facility.Id, new AddFloatPoolMemberModel { Email = clinician.Email, HomeUnitIds = units ?? [] });
    }

    private async Task<HashSet<Guid>> Offered(Guid shiftId)
        => (await _s.Context.NotificationLog.AsNoTracking()
            .Where(x => x.ShiftId == shiftId && x.Kind == NotificationKindConstants.ShiftOffered && x.Channel == NotificationChannelConstants.Log && x.Status == NotificationStatusConstants.Sent)
            .Select(x => x.ClinicianId!.Value).ToListAsync()).ToHashSet();

    private async Task Run(DateTime at)
    {
        _s.H.Clock.Set(at);
        await _s.H.Create<EscalationJob>().Process();
    }

    [Fact]
    public async Task APoolMember_IsOfferedFirst_AndTheAgencyAfterTheWait()
    {
        await AddToPool(_s.Nurse);

        var shiftId = await _s.PostShift();
        Assert.Equal([_s.Nurse.Id], await Offered(shiftId));

        await Run(Posted.AddMinutes(20));
        Assert.Single(await Offered(shiftId));

        await Run(Posted.AddMinutes(35)); // the default wait is 30 minutes
        Assert.Equal(2, (await Offered(shiftId)).Count);
        Assert.Contains(_agencyNurse.Id, await Offered(shiftId));
    }

    [Fact]
    public async Task TheWait_IsTheFacilitysToSet_AndAFacilityWithoutAPoolOffersEveryoneAtOnce()
    {
        _s.As(_s.FacilityManager);
        var shiftBefore = await _s.PostShift();
        Assert.Equal(2, (await Offered(shiftBefore)).Count);

        await AddToPool(_s.Nurse);
        await Pool.SaveSettings(_s.Facility.Id, new SaveFloatPoolSettingsModel { FirstMinutes = 90 });
        var shiftId = await _s.PostShift(new LocalDateTime(2026, 10, 21, 7, 0), new LocalDateTime(2026, 10, 21, 19, 0));
        await Run(Posted.AddMinutes(60));
        Assert.Single(await Offered(shiftId));
        await Run(Posted.AddMinutes(95));
        Assert.Equal(2, (await Offered(shiftId)).Count);
    }

    [Fact]
    public async Task APoolMemberWithHomeUnits_IsOnlyOfferedThoseUnits()
    {
        var other = new FacilityUnit { FacilityId = _s.Facility.Id, Name = "ER", UnitType = UnitTypeConstants.Er };
        _s.Context.FacilityUnit.Add(other);
        await _s.Context.SaveChangesAsync();
        await AddToPool(_s.Nurse, [other.Id]);

        var shiftId = await _s.PostShift(); // an ICU shift

        Assert.Empty(await Offered(shiftId)); // the pool does not cover the ICU, and the agency waits for the wait to pass
    }

    [Fact]
    public async Task APoolBooking_IsTheFacilitys_AnAgencyBookingIsNot()
    {
        await AddToPool(_s.Nurse);
        var first = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        var second = await _s.PostShift(new LocalDateTime(2026, 10, 21, 7, 0), new LocalDateTime(2026, 10, 21, 19, 0));

        _s.As(_s.NurseUser);
        await _s.H.Get<IBookingService>().Claim(first);
        _s.As(_agencyUser);
        await _s.H.Get<IBookingService>().Claim(second);

        Assert.Equal(WorkerSourceConstants.FacilityFloatPool, (await _s.Context.Booking.AsNoTracking().SingleAsync(x => x.ShiftId == first)).WorkerSource);
        Assert.Equal(WorkerSourceConstants.Agency, (await _s.Context.Booking.AsNoTracking().SingleAsync(x => x.ShiftId == second)).WorkerSource);
    }

    [Fact]
    public async Task APoolShift_HasNoAgencyBillOrPay_OnlyThePlatformFee_AndTheSavingsSayWhatItIs()
    {
        // Two worked 12-hour shifts (11.5 billed hours each, bill 100, pay 60): one agency, one pool.
        await AddWorkedShift(new DateTime(2026, 10, 5, 13, 0, 0, DateTimeKind.Utc), WorkerSourceConstants.Agency);
        await AddWorkedShift(new DateTime(2026, 10, 12, 13, 0, 0, DateTimeKind.Utc), WorkerSourceConstants.FacilityFloatPool);
        _s.As(_s.Admin);
        await _s.H.Get<IValueService>().SaveBaseline(_s.Facility.Id, new SaveBaselineModel { Discipline = DisciplineConstants.RegisteredNurse, EffectiveFrom = new LocalDate(2026, 1, 1), HourlyCost = 120m, Label = "Agency rate" });

        var report = await _s.H.Get<IAnalyticsService>().GetFinancials(new AnalyticsFilterModel { From = new LocalDate(2026, 10, 1), To = new LocalDate(2026, 10, 31) });

        Assert.Equal(23m, report.Totals.BilledHours);
        Assert.Equal(11.5m, report.Totals.FloatPoolHours);
        Assert.Equal(34.5m, report.Totals.PlatformFees); // 11.5 hours at the default $3
        Assert.Equal(1150m + 34.5m, report.Totals.Revenue); // the agency shift's bill, plus the pool shift's fee
        Assert.Equal(690m, report.Totals.PayCost); // only the agency shift is paid by the agency

        _s.H.Clock.Set(new DateTime(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc));
        var month = (await _s.H.Get<IValueService>().GetFacility(_s.Facility.Id)).Savings.Single(x => x.Period == "Month");
        Assert.Equal(11.5m, month.FloatPoolHours);
        Assert.Equal(1380m - 34.5m, month.FloatPoolSavings); // 11.5 h at the $120 baseline, less the fee
    }

    private async Task AddWorkedShift(DateTime startUtc, WorkerSourceConstants source)
    {
        var shift = new Shift
        {
            FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse, StartTimestamp = startUtc, EndTimestamp = startUtc.AddHours(12),
            TimeZoneId = _s.Facility.TimeZoneId, ShiftType = ShiftTypeConstants.Day, UnpaidBreakMinutes = 30, BillRate = 100m, PayRate = 60m, Status = ShiftStatusConstants.Completed,
            PostedTimestamp = startUtc.AddDays(-3), RequiredCertifications = [CertificationConstants.Bls],
        };
        _s.Context.Shift.Add(shift);
        _s.Context.Booking.Add(new Booking { ShiftId = shift.Id, ClinicianId = _s.Nurse.Id, Status = BookingStatusConstants.Completed, BookedTimestamp = startUtc.AddDays(-2), WorkerSource = source });
        await _s.Context.SaveChangesAsync();
    }

    [Fact]
    public async Task TheList_ShowsMembersAndTheirHours_AndLeavingKeepsTheRow()
    {
        await AddToPool(_s.Nurse);
        await AddWorkedShift(new DateTime(2026, 10, 12, 13, 0, 0, DateTimeKind.Utc), WorkerSourceConstants.FacilityFloatPool);

        var pool = await Pool.Get(_s.Facility.Id);
        var member = Assert.Single(pool.Members);
        Assert.True(member.IsActive);
        Assert.Equal(1, member.ShiftsWorked);
        Assert.Equal(11.5m, member.HoursWorked);
        Assert.Equal(3m, pool.FeePerHour);
        Assert.Equal(30, pool.FirstMinutes);

        pool = await Pool.Remove(_s.Facility.Id, _s.Nurse.Id);
        Assert.False(pool.Members.Single().IsActive);
        var shiftId = await _s.PostShift();
        Assert.Equal(2, (await Offered(shiftId)).Count); // no pool, so everyone at once

        pool = await Pool.Add(_s.Facility.Id, new AddFloatPoolMemberModel { Email = _s.Nurse.Email });
        Assert.True(pool.Members.Single().IsActive);
        Assert.Equal(1, await _s.Context.FloatPoolMember.CountAsync()); // joining again reuses the row
    }

    [Fact]
    public async Task AddingAMember_NeedsAKnownClinician_OnceOnly_AndTellsThemByEmail()
    {
        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<RequestValidationException>(() => Pool.Add(_s.Facility.Id, new AddFloatPoolMemberModel { Email = "nobody@example.com" }));
        await Assert.ThrowsAsync<RequestValidationException>(() => Pool.Add(_s.Facility.Id, new AddFloatPoolMemberModel { Email = _s.Nurse.Email, HomeUnitIds = [Guid.NewGuid()] }));

        await Pool.Add(_s.Facility.Id, new AddFloatPoolMemberModel { Email = _s.Nurse.Email });
        await Assert.ThrowsAsync<EntityExistsException>(() => Pool.Add(_s.Facility.Id, new AddFloatPoolMemberModel { Email = _s.Nurse.Email }));

        var log = await _s.Context.NotificationLog.AsNoTracking().Where(x => x.Kind == NotificationKindConstants.FloatPoolAdded && x.Channel == NotificationChannelConstants.Email).ToListAsync();
        Assert.Equal(_s.Nurse.Id, Assert.Single(log).ClinicianId);
    }

    [Fact]
    public async Task OnlyTheFacilitysManager_OrAnAdmin_ManagesThePool()
    {
        _s.As(_s.Admin);
        await Pool.Get(_s.Facility.Id);
        _s.As(_s.Scheduler);
        await Assert.ThrowsAsync<ForbiddenException>(() => Pool.Get(_s.Facility.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => Pool.Add(_s.Facility.Id, new AddFloatPoolMemberModel { Email = _s.Nurse.Email }));
        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => Pool.Get(_s.Facility.Id));

        var elsewhere = new Facility { Name = "Elsewhere", TimeZoneId = "America/Chicago", State = "TX" };
        _s.Context.Facility.Add(elsewhere);
        await _s.Context.SaveChangesAsync();
        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Pool.Get(elsewhere.Id));
    }
}
