using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Services;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Posting shifts: rate defaults, who may set rates, bulk posting, scope, time zones.</summary>
public class ShiftTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private IShiftService Shifts => _s.H.Get<IShiftService>();

    [Fact]
    public async Task Create_TakesRatesFromTheRateCard_AndTheUnitsDefaultCertifications()
    {
        var id = await _s.PostShift();

        _s.As(_s.Admin);
        var shift = await Shifts.Get(id);

        Assert.Equal(95m, shift.BillRate);
        Assert.Equal(62m, shift.PayRate);
        Assert.Equal(ShiftTypeConstants.Day, shift.ShiftType);
        Assert.Equal([CertificationConstants.Bls, CertificationConstants.Acls], shift.RequiredCertifications);   // ICU defaults
        Assert.Equal(ShiftStatusConstants.Open, shift.Status);
    }

    [Fact]
    public async Task FacilityUser_NeverSeesPayRates_AndCannotSetRates()
    {
        var id = await _s.PostShift();

        _s.As(_s.FacilityManager);
        var shift = await Shifts.Get(id);
        Assert.Equal(95m, shift.BillRate);
        Assert.Null(shift.PayRate);

        await Assert.ThrowsAsync<ForbiddenException>(() => Shifts.Create(new SaveShiftModel
        {
            FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse,
            Start = Scenario.DayShiftStart.PlusDays(3), End = Scenario.DayShiftEnd.PlusDays(3), BillRate = 200m, PayRate = 150m,
        }));
    }

    [Fact]
    public async Task Create_WithoutARateCard_IsRejected()
    {
        _s.As(_s.FacilityManager);

        await Assert.ThrowsAsync<RequestValidationException>(() => Shifts.Create(new SaveShiftModel
        {
            FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.PhysicalTherapist,
            Start = Scenario.DayShiftStart, End = Scenario.DayShiftEnd,
        }));
    }

    [Fact]
    public async Task Create_InThePast_IsRejected()
    {
        _s.As(_s.FacilityManager);

        await Assert.ThrowsAsync<RequestValidationException>(() => Shifts.Create(new SaveShiftModel
        {
            FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse,
            Start = new LocalDateTime(2026, 10, 1, 7, 0), End = new LocalDateTime(2026, 10, 1, 19, 0),
        }));
    }

    [Fact]
    public async Task FacilityUser_CannotPostForAnotherFacility_ItIsA404()
    {
        _s.As(_s.Admin);
        var other = await _s.H.Get<IFacilityService>().Create(new SaveFacilityModel { Name = "Other Hospital", TimeZoneId = "America/Denver", State = "CO" });

        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Shifts.Create(new SaveShiftModel
        {
            FacilityId = other.FacilityId, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse,
            Start = Scenario.DayShiftStart, End = Scenario.DayShiftEnd,
        }));
    }

    [Fact]
    public async Task BulkCreate_PostsEveryDayAndPosition_InOneGo()
    {
        _s.As(_s.FacilityManager);

        var shifts = await Shifts.BulkCreate(new BulkCreateShiftModel
        {
            FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse,
            Days = [new LocalDate(2026, 10, 20), new LocalDate(2026, 10, 21), new LocalDate(2026, 10, 22)],
            StartTime = new LocalTime(21, 0), EndTime = new LocalTime(9, 0), Positions = 2, Post = true,
        });

        Assert.Equal(6, shifts.Count);
        Assert.All(shifts, x => Assert.Equal(ShiftTypeConstants.Night, x.ShiftType));
        Assert.All(shifts, x => Assert.Equal(12 * 60, x.PaidMinutes));    // overnight: the end is the next morning
        Assert.All(shifts, x => Assert.Equal(ShiftStatusConstants.Open, x.Status));
    }

    [Fact]
    public async Task OvernightShiftAcrossFallBack_IsThirteenHours()
    {
        // Clocks go back in Chicago at 02:00 on Sunday 2026-11-01.
        var id = await _s.PostShift(new LocalDateTime(2026, 10, 31, 19, 0), new LocalDateTime(2026, 11, 1, 7, 0));

        _s.As(_s.Admin);
        var shift = await Shifts.Get(id);

        Assert.Equal(13 * 60, shift.PaidMinutes);
        Assert.Equal(new LocalDateTime(2026, 11, 1, 7, 0), shift.End);
    }

    [Fact]
    public async Task Update_IsRefusedWhileRequestsAreWaiting_AndIncentiveIsASeparateLine()
    {
        var id = await _s.PostShift();

        _s.As(_s.FacilityManager);
        var boosted = await Shifts.AddIncentive(id, new AddIncentiveModel { IncentiveAmount = 15m, IncentiveNote = "Hard to fill" });
        Assert.Equal(15m, boosted.IncentiveAmount);
        Assert.Equal(95m, boosted.BillRate);    // the base rate is untouched (D8)

        _s.Context.ShiftRequest.Add(new ShiftRequest { ShiftId = id, ClinicianId = _s.Nurse.Id, RequestedTimestamp = _s.H.Clock.CurrentDate, Status = ShiftRequestStatusConstants.Pending });
        await _s.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<EntityInUseException>(() => Shifts.Update(id, new SaveShiftModel
        {
            FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse,
            Start = Scenario.DayShiftStart, End = Scenario.DayShiftEnd,
        }));
    }

    [Fact]
    public async Task ShiftsForMe_ListsOnlyEligibleOpenShifts_AndAClinicianCannotReadAnIneligibleOne()
    {
        var eligible = await _s.PostShift();
        var (_, uncredentialed) = _s.AddNurse("Eli", "Nocreds", credentialed: false);

        _s.As(_s.NurseUser);
        var mine = (await _s.H.Get<IEligibilityService>().ListShiftsForMe(new ShiftsForMeFilterModel())).Items;
        Assert.Equal([eligible], mine.Select(x => x.ShiftId));
        Assert.Null(mine[0].BillRate);

        _s.As(uncredentialed);
        Assert.Empty((await _s.H.Get<IEligibilityService>().ListShiftsForMe(new ShiftsForMeFilterModel())).Items);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Shifts.Get(eligible));
    }
}
