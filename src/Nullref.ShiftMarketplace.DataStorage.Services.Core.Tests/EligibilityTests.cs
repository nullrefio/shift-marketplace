using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Utilities;
using Nullref.ShiftMarketplace.Integrations.CredentialVault;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>
/// The pure eligibility core (decision D5), one test per requirement. The shift is Tuesday 2026-10-20 07:00-19:00 in Chicago
/// (12:00Z to 00:00Z), an ICU shift at a Texas facility needing BLS and ACLS.
/// </summary>
public class EligibilityTests
{
    private static readonly DateTime s_start = new(2026, 10, 20, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime s_end = new(2026, 10, 21, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly s_shiftDate = new(2026, 10, 20);

    private static ShiftFacts Shift(int minimumYears = 0, IReadOnlyCollection<CertificationConstants>? certs = null) => new(
        Guid.NewGuid(), Guid.NewGuid(), "TX", 32.78, -96.80, UnitTypeConstants.Icu, DisciplineConstants.RegisteredNurse,
        s_start, s_end, "America/Chicago", certs ?? [CertificationConstants.Bls, CertificationConstants.Acls], minimumYears);

    private static Clinician Nurse() => new()
    {
        FirstName = "Casey", LastName = "Nurse", Discipline = DisciplineConstants.RegisteredNurse, HomeState = "TX",
        HomeLatitude = 32.9, HomeLongitude = -96.9, TravelRadiusMiles = 50, TimeZoneId = "America/Chicago",
    };

    private static List<CredentialStatusModel> FullCredentials(DateOnly? expiry = null)
    {
        var e = expiry ?? new DateOnly(2027, 12, 31);
        return
        [
            new(CredentialTypeConstants.StateLicense, null, DisciplineConstants.RegisteredNurse, "TX", e, CredentialStatusConstants.Current),
            new(CredentialTypeConstants.Certification, CertificationConstants.Bls, null, null, e, CredentialStatusConstants.Current),
            new(CredentialTypeConstants.Certification, CertificationConstants.Acls, null, null, e, CredentialStatusConstants.Current),
            new(CredentialTypeConstants.ExclusionCheck, null, null, null, null, CredentialStatusConstants.Current),
        ];
    }

    private static EligibilityResult Run(
        Clinician? clinician = null, ShiftFacts? shift = null, List<CredentialStatusModel>? credentials = null,
        List<BookingSlot>? bookings = null, bool blocked = false, bool compact = false,
        List<ClinicianUnitExperience>? experience = null, List<ClinicianAvailability>? availability = null)
        => EligibilityRules.Evaluate(clinician ?? Nurse(), experience ?? [], availability ?? [], shift ?? Shift(), credentials ?? FullCredentials(), bookings ?? [], blocked, new FakeCompactRegistry(compact));

    private static void AssertFails(EligibilityResult result, EligibilityRequirementConstants requirement)
    {
        Assert.False(result.IsEligible);
        Assert.Contains(result.Unmet, x => x.Requirement == requirement);
        Assert.Single(result.Unmet);
    }

    [Fact]
    public void FullyQualified_IsEligible_AndEveryRequirementIsMet()
    {
        var result = Run();

        Assert.True(result.IsEligible);
        Assert.Equal(10, result.Met.Count);
    }

    [Fact]
    public void CertificationExpiredOnTheShiftDate_Fails()
    {
        var creds = FullCredentials();
        creds[1] = creds[1] with { ExpiresOn = s_shiftDate.AddDays(-1) };

        AssertFails(Run(credentials: creds), EligibilityRequirementConstants.Certification);
    }

    [Fact]
    public void CertificationExpiringOnTheShiftDate_StillCounts()
    {
        var creds = FullCredentials();
        creds[1] = creds[1] with { ExpiresOn = s_shiftDate };

        Assert.True(Run(credentials: creds).IsEligible);
    }

    [Fact]
    public void RequiredCertificationNotOnFile_Fails()
        => AssertFails(Run(credentials: FullCredentials().Where(x => x.Certification != CertificationConstants.Acls).ToList()), EligibilityRequirementConstants.Certification);

    [Fact]
    public void LicenseValidTodayButExpiredByTheShift_Fails()
    {
        // Today is 2026-10-14 and the license is current; it lapses on the 15th, before the shift on the 20th.
        var creds = FullCredentials();
        creds[0] = creds[0] with { ExpiresOn = new DateOnly(2026, 10, 15) };

        AssertFails(Run(credentials: creds), EligibilityRequirementConstants.License);
    }

    [Fact]
    public void LicenseInAnotherState_WithoutACompactRoute_Fails()
    {
        var creds = FullCredentials();
        creds[0] = creds[0] with { State = "NM" };

        AssertFails(Run(credentials: creds), EligibilityRequirementConstants.License);
    }

    [Fact]
    public void MultistateLicenseFromTheHomeState_InAMemberState_Passes()
    {
        var creds = FullCredentials();
        creds[0] = new CredentialStatusModel(CredentialTypeConstants.MultistateLicense, null, DisciplineConstants.RegisteredNurse, "TX", new DateOnly(2027, 12, 31), CredentialStatusConstants.Current);
        var shift = Shift() with { FacilityState = "OK" };

        Assert.True(Run(credentials: creds, shift: shift, compact: true).IsEligible);
        AssertFails(Run(credentials: creds, shift: shift, compact: false), EligibilityRequirementConstants.License);
    }

    [Fact]
    public void MultistateLicenseNotIssuedByTheHomeState_DoesNotCount()
    {
        var creds = FullCredentials();
        creds[0] = new CredentialStatusModel(CredentialTypeConstants.MultistateLicense, null, DisciplineConstants.RegisteredNurse, "FL", new DateOnly(2027, 12, 31), CredentialStatusConstants.Current);

        AssertFails(Run(credentials: creds, compact: true), EligibilityRequirementConstants.License);
    }

    [Fact]
    public void ExclusionCheckMissing_Listed_OrPending_Fails()
    {
        var withoutCheck = FullCredentials().Where(x => x.CredentialType != CredentialTypeConstants.ExclusionCheck).ToList();
        AssertFails(Run(credentials: withoutCheck), EligibilityRequirementConstants.Exclusion);

        foreach (var status in new[] { CredentialStatusConstants.Excluded, CredentialStatusConstants.Pending })
        {
            var creds = FullCredentials();
            creds[3] = creds[3] with { Status = status };
            AssertFails(Run(credentials: creds), EligibilityRequirementConstants.Exclusion);
        }
    }

    [Fact]
    public void BlockedByTheFacility_Fails()
        => AssertFails(Run(blocked: true), EligibilityRequirementConstants.Blocked);

    [Fact]
    public void OverlappingBooking_Fails_ButAdjacentOneDoesNot()
    {
        var overlapping = new BookingSlot(Guid.NewGuid(), s_start.AddHours(10), s_end.AddHours(10));
        var adjacent = new BookingSlot(Guid.NewGuid(), s_end, s_end.AddHours(12));

        AssertFails(Run(bookings: [overlapping]), EligibilityRequirementConstants.Overlap);
        Assert.True(Run(bookings: [adjacent]).IsEligible);
    }

    [Fact]
    public void OutsideTheTravelRadius_Fails_AndUnknownDistanceDoesNot()
    {
        var far = Nurse();
        far.HomeLatitude = 41.88;
        far.HomeLongitude = -87.63; // Chicago, about 800 miles away

        AssertFails(Run(clinician: far), EligibilityRequirementConstants.Distance);

        var unknown = Nurse();
        unknown.HomeLatitude = null;
        unknown.HomeLongitude = null;
        Assert.True(Run(clinician: unknown).IsEligible);
    }

    [Fact]
    public void ShiftNeedingMoreUnitExperienceThanTheClinicianHas_Fails()
    {
        var experience = new List<ClinicianUnitExperience> { new() { UnitType = UnitTypeConstants.Icu, Years = 1 } };

        AssertFails(Run(shift: Shift(minimumYears: 2), experience: experience), EligibilityRequirementConstants.UnitExperience);
        Assert.True(Run(shift: Shift(minimumYears: 1), experience: experience).IsEligible);
    }

    [Fact]
    public void WrongDiscipline_Fails()
    {
        var therapist = Nurse();
        therapist.Discipline = DisciplineConstants.RespiratoryTherapist;

        AssertFails(Run(clinician: therapist), EligibilityRequirementConstants.Discipline);
    }

    [Fact]
    public void WeeklyWindowsThatDoNotCoverTheShift_Fail_AndABlackoutAlwaysWins()
    {
        // Tuesday = 2. 07:00 to 19:00 is minutes 420 to 1140.
        List<ClinicianAvailability> Window(int from, int to) =>
            [new() { Kind = AvailabilityKindConstants.Weekly, DayOfWeek = DayOfWeekConstants.Tuesday, StartMinuteOfDay = from, EndMinuteOfDay = to }];

        Assert.True(Run(availability: Window(360, 1200)).IsEligible);
        AssertFails(Run(availability: Window(480, 1200)), EligibilityRequirementConstants.Availability);

        var blackout = new ClinicianAvailability { Kind = AvailabilityKindConstants.Blackout, BlackoutStartTimestamp = s_start.AddHours(1), BlackoutEndTimestamp = s_start.AddHours(2) };
        AssertFails(Run(availability: [blackout]), EligibilityRequirementConstants.Availability);
    }

    [Fact]
    public void InactiveClinician_Fails()
    {
        var inactive = Nurse();
        inactive.IsActive = false;

        AssertFails(Run(clinician: inactive), EligibilityRequirementConstants.ClinicianActive);
    }
}
