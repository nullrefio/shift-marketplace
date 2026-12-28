using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>"shifts for me" filters in SQL first, so no eligible shift is lost behind the first N rows.</summary>
public class ShiftsForMeTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private async Task<List<Guid>> Mine(ShiftsForMeFilterModel? paging = null)
    {
        _s.As(_s.NurseUser);
        return (await _s.H.Get<IEligibilityService>().ListShiftsForMe(paging ?? new ShiftsForMeFilterModel { PageSize = 500 })).Items.Select(x => x.ShiftId).ToList();
    }

    private async Task<(Facility Facility, FacilityUnit Unit)> AddFacility(string name, double? latitude, double? longitude)
    {
        var facility = new Facility { Name = name, TimeZoneId = "America/Chicago", State = "TX", Latitude = latitude, Longitude = longitude };
        _s.Context.Facility.Add(facility);
        var unit = new FacilityUnit { FacilityId = facility.Id, Name = "ICU", UnitType = UnitTypeConstants.Icu };
        _s.Context.FacilityUnit.Add(unit);
        await _s.Context.SaveChangesAsync();
        return (facility, unit);
    }

    private async Task<Guid> AddOpenShift(Facility facility, FacilityUnit unit, DateTime startUtc)
    {
        var shift = new Shift
        {
            FacilityId = facility.Id, FacilityUnitId = unit.Id, Discipline = DisciplineConstants.RegisteredNurse,
            StartTimestamp = startUtc, EndTimestamp = startUtc.AddHours(12), TimeZoneId = facility.TimeZoneId, ShiftType = ShiftTypeConstants.Day,
            BillRate = 95m, PayRate = 62m, Status = ShiftStatusConstants.Open,
            RequiredCertifications = [CertificationConstants.Bls, CertificationConstants.Acls],
        };
        _s.Context.Shift.Add(shift);
        await _s.Context.SaveChangesAsync();
        return shift.Id;
    }

    [Fact]
    public async Task AnEligibleShift_ThatWouldHaveBeenNumberTwoHundredOne_IsReturned()
    {
        // 250 open shifts at a facility far outside the radius, all earlier than the one the nurse can take.
        var (far, farUnit) = await AddFacility("Far Hospital", 47.6, -122.3);   // Seattle; the nurse lives near Dallas and travels 50 miles
        for (var i = 0; i < 250; i++)
            await AddOpenShift(far, farUnit, new DateTime(2026, 10, 20, 12, 0, 0, DateTimeKind.Utc).AddHours(i * 13));

        var last = await AddOpenShift(_s.Facility, _s.Icu, new DateTime(2027, 3, 1, 12, 0, 0, DateTimeKind.Utc));

        Assert.Equal([last], await Mine());
    }

    [Fact]
    public async Task AShiftOutsideTheTravelRadius_IsNeverReturned_AndOneInsideIs()
    {
        var (near, nearUnit) = await AddFacility("Near Hospital", 32.95, -96.85);
        var (outside, outsideUnit) = await AddFacility("Outside Hospital", 35.5, -97.5);   // Oklahoma City, roughly 190 miles away
        var inside = await AddOpenShift(near, nearUnit, new DateTime(2026, 10, 22, 12, 0, 0, DateTimeKind.Utc));
        await AddOpenShift(outside, outsideUnit, new DateTime(2026, 10, 22, 12, 0, 0, DateTimeKind.Utc));

        Assert.Equal([inside], await Mine());
    }

    [Fact]
    public async Task AFacilityWithoutCoordinates_IsNotExcluded_BecauseTheDistanceRuleDoesNotExcludeIt()
    {
        var (unknown, unknownUnit) = await AddFacility("Unmapped Hospital", null, null);
        var id = await AddOpenShift(unknown, unknownUnit, new DateTime(2026, 10, 22, 12, 0, 0, DateTimeKind.Utc));

        Assert.Equal([id], await Mine());
    }

    [Fact]
    public async Task ABlockedFacility_AndAnOverlappingBooking_AreFilteredOut()
    {
        var (blockedFacility, blockedUnit) = await AddFacility("Blocking Hospital", 32.9, -96.9);
        await AddOpenShift(blockedFacility, blockedUnit, new DateTime(2026, 10, 22, 12, 0, 0, DateTimeKind.Utc));
        _s.Context.FacilityClinicianBlock.Add(new FacilityClinicianBlock { FacilityId = blockedFacility.Id, ClinicianId = _s.Nurse.Id });

        // Book the nurse on an instant-book shift, then post another that overlaps it.
        var booked = await _s.PostShift(new LocalDateTime(2026, 10, 21, 7, 0), new LocalDateTime(2026, 10, 21, 19, 0), ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);
        await _s.H.Get<IBookingService>().Claim(booked);
        var overlapping = await _s.PostShift(new LocalDateTime(2026, 10, 21, 13, 0), new LocalDateTime(2026, 10, 21, 23, 0));
        var clear = await _s.PostShift(new LocalDateTime(2026, 10, 23, 7, 0), new LocalDateTime(2026, 10, 23, 19, 0));
        await _s.Context.SaveChangesAsync();

        var mine = await Mine();
        Assert.Equal([clear], mine);
        Assert.DoesNotContain(overlapping, mine);
    }

    [Fact]
    public async Task TheListIsPaged_FavouritesFirst_ThenByStart()
    {
        var ids = new List<Guid>();
        foreach (var day in new[] { 22, 23, 24 })
            ids.Add(await AddOpenShift(_s.Facility, _s.Icu, new DateTime(2026, 10, day, 12, 0, 0, DateTimeKind.Utc)));

        var first = await Mine(new ShiftsForMeFilterModel { PageSize = 2 });
        var second = await Mine(new ShiftsForMeFilterModel { PageSize = 2, PageNumber = 2 });

        Assert.Equal(ids.Take(2), first);
        Assert.Equal(ids.Skip(2), second);
    }
}
