using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Services;
using Nullref.ShiftMarketplace.Integrations.CredentialVault;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>
/// A small, deterministic world on the pinned clock (Wednesday 2026-10-14 12:00 UTC): one Texas facility with an ICU, a rate card,
/// a facility manager, an agency admin, and a fully credentialed RN. Tests add to it through the real services.
/// </summary>
public sealed class Scenario : IDisposable
{
    public const string Password = "Correct-horse-1";

    public ServiceHarness H { get; }
    public DataContext Context => H.Context;

    public AppUser Admin { get; private set; } = null!;
    public AppUser FacilityManager { get; private set; } = null!;
    public AppUser Scheduler { get; private set; } = null!;
    public Facility Facility { get; private set; } = null!;
    public FacilityUnit Icu { get; private set; } = null!;
    public Clinician Nurse { get; private set; } = null!;
    public AppUser NurseUser { get; private set; } = null!;

    /// <summary>Tuesday 2026-10-20 07:00 Chicago (CDT, UTC-5), 12 hours.</summary>
    public static readonly NodaTime.LocalDateTime DayShiftStart = new(2026, 10, 20, 7, 0);
    public static readonly NodaTime.LocalDateTime DayShiftEnd = new(2026, 10, 20, 19, 0);

    public Scenario(Action<DbContextOptionsBuilder>? configureDatabase = null)
    {
        H = new ServiceHarness(configureDatabase);
        Admin = Account(UserRoleConstants.Admin, "admin");
        FacilityManager = Account(UserRoleConstants.FacilityManager, "manager");
        Scheduler = Account(UserRoleConstants.Scheduler, "scheduler");

        Facility = new Facility { Name = "General Hospital", TimeZoneId = "America/Chicago", State = "TX", Latitude = 32.78, Longitude = -96.80 };
        Context.Facility.Add(Facility);
        Icu = new FacilityUnit { FacilityId = Facility.Id, Name = "ICU", UnitType = UnitTypeConstants.Icu };
        Context.FacilityUnit.Add(Icu);
        Context.FacilityUser.Add(new FacilityUser { AppUserId = FacilityManager.Id, FacilityId = Facility.Id });
        foreach (var shiftType in new[] { ShiftTypeConstants.Day, ShiftTypeConstants.Evening, ShiftTypeConstants.Night })
            Context.RateCard.Add(new RateCard { FacilityId = Facility.Id, Discipline = DisciplineConstants.RegisteredNurse, ShiftType = shiftType, BillRate = 95m, PayRate = 62m, EffectiveFrom = new DateOnly(2026, 1, 1) });
        Context.SaveChanges();

        (Nurse, NurseUser) = AddNurse("Casey", "Nurse");
    }

    public void Dispose() => H.Dispose();

    public void As(AppUser user) => H.SignInAs(user);

    private AppUser Account(UserRoleConstants role, string name)
    {
        var user = new AppUser { Email = $"{name}-{Guid.NewGuid():N}@example.com", DisplayName = name, Role = role, PasswordHash = PasswordHasher.Hash(Password) };
        Context.AppUser.Add(user);
        return user;
    }

    /// <summary>A Texas RN with a current TX license, BLS, ACLS and a clear exclusion check, living near the facility.</summary>
    public (Clinician Clinician, AppUser User) AddNurse(string first, string last, bool credentialed = true)
    {
        var user = Account(UserRoleConstants.Clinician, first.ToLowerInvariant());
        var clinician = new Clinician
        {
            AppUserId = user.Id, FirstName = first, LastName = last, Email = user.Email, Discipline = DisciplineConstants.RegisteredNurse,
            HomeState = "TX", HomeLatitude = 32.9, HomeLongitude = -96.9, TravelRadiusMiles = 50, TimeZoneId = "America/Chicago",
        };
        Context.Clinician.Add(clinician);
        if (credentialed)
        {
            var expires = new DateOnly(2027, 12, 31);
            Context.ClinicianCredentialSnapshot.AddRange(
                new ClinicianCredentialSnapshot { ClinicianId = clinician.Id, CredentialType = CredentialTypeConstants.StateLicense, Discipline = DisciplineConstants.RegisteredNurse, State = "TX", ExpiresOn = expires, Status = CredentialStatusConstants.Current },
                new ClinicianCredentialSnapshot { ClinicianId = clinician.Id, CredentialType = CredentialTypeConstants.Certification, Certification = CertificationConstants.Bls, ExpiresOn = expires, Status = CredentialStatusConstants.Current },
                new ClinicianCredentialSnapshot { ClinicianId = clinician.Id, CredentialType = CredentialTypeConstants.Certification, Certification = CertificationConstants.Acls, ExpiresOn = expires, Status = CredentialStatusConstants.Current },
                new ClinicianCredentialSnapshot { ClinicianId = clinician.Id, CredentialType = CredentialTypeConstants.ExclusionCheck, Status = CredentialStatusConstants.Current });
        }

        Context.SaveChanges();
        return (clinician, user);
    }

    /// <summary>Posts an open ICU day shift at the scenario facility as the facility manager and returns its id.</summary>
    public async Task<Guid> PostShift(NodaTime.LocalDateTime? start = null, NodaTime.LocalDateTime? end = null, ClaimModeConstants? claimMode = null, bool post = true)
    {
        if (claimMode is not null)
        {
            var facility = await Context.Facility.FirstAsync(x => x.Id == Facility.Id);
            facility.ClaimMode = claimMode.Value;
            await Context.SaveChangesAsync();
        }

        As(FacilityManager);
        var shift = await H.Get<IShiftService>().Create(new SaveShiftModel
        {
            FacilityId = Facility.Id,
            FacilityUnitId = Icu.Id,
            Discipline = DisciplineConstants.RegisteredNurse,
            Start = start ?? DayShiftStart,
            End = end ?? DayShiftEnd,
            Post = post,
        });
        return shift.ShiftId;
    }

    /// <summary>The shift's start instant in UTC.</summary>
    public async Task<DateTime> StartOf(Guid shiftId) => (await Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).StartTimestamp;
}

/// <summary>A compact registry whose answer the test chooses.</summary>
public sealed class FakeCompactRegistry(bool answer) : ICompactRegistry
{
    public bool IsMultistateRoute(string homeState, string targetState, DateOnly date) => answer;
}
