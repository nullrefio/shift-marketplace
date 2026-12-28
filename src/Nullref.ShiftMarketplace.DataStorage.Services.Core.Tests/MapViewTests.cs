using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>The map shows where shifts are, and who could work one, without a facility seeing where clinicians live.</summary>
public class MapViewTests : IDisposable
{
    private readonly Scenario _s = new();

    public MapViewTests()
    {
        _s.H.Clock.Set(new DateTime(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc));
    }

    public void Dispose() => _s.Dispose();

    [Fact]
    public async Task AShiftOnTheClinicianList_CarriesTheFacilitysPlace()
    {
        await _s.PostShift();
        _s.As(_s.NurseUser);
        var shift = (await _s.H.Get<IEligibilityService>().ListShiftsForMe(new ShiftsForMeFilterModel { PageSize = 50 })).Items.Single();

        Assert.Equal(32.78, shift.FacilityLatitude);
        Assert.Equal(-96.80, shift.FacilityLongitude);
    }

    [Fact]
    public async Task WhoCouldWorkThis_GivesAgencyStaffHomeLocations_AndAFacilityOnlyTheCount()
    {
        var shiftId = await _s.PostShift();
        var eligibility = _s.H.Get<IEligibilityService>();

        _s.As(_s.Scheduler);
        var forStaff = await eligibility.ListEligibleClinicians(shiftId);
        Assert.Equal(_s.Nurse.Id, forStaff.Single().ClinicianId);
        Assert.Equal(32.9, forStaff.Single().HomeLatitude);
        Assert.Equal(-96.9, forStaff.Single().HomeLongitude);

        _s.As(_s.FacilityManager);
        var forFacility = await eligibility.ListEligibleClinicians(shiftId);
        Assert.Single(forFacility);
        Assert.Null(forFacility.Single().HomeLatitude);
        Assert.Null(forFacility.Single().HomeLongitude);
    }
}
