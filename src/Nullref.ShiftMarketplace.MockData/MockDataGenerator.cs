using Nullref.Common.ModelBases;
using Nullref.ShiftMarketplace.DataStorage.Services.Core;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FacilityPreference.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FacilityPreference.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Rating.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Rating.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.RateCard.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.RateCard.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

namespace Nullref.ShiftMarketplace.MockData;

public sealed class MockDataOptions
{
    /// <summary>Seeds every random choice: the same seed on the same day gives the same data.</summary>
    public int Seed { get; set; } = 20260101;

    public int Clinicians { get; set; } = 250;

    /// <summary>Days of history to simulate before today.</summary>
    public int PastDays { get; set; } = 14;

    /// <summary>Days of future shifts to leave posted after today.</summary>
    public int FutureDays { get; set; } = 14;
}

/// <summary>
/// Fills an empty database with a believable agency: eight facilities in five time zones, thirty units, about 250 clinicians (nurses,
/// respiratory and physical therapists) with mixed credentials, availability and reliability, and four weeks of shifts at every status
///. The marketplace behaviour (posting, claiming, requesting, accepting, cancelling, checking in and out, rating, the
/// lifecycle sweep) goes through the real services as the person who would do it, on a clock the generator moves forward day by day, so
/// reliability scores, notification logs and Timesheets queue rows are the engine's, not hand-written. Clinicians, their accounts and
/// their credentials are inserted directly (setup data, one shared password hash). Dates are relative to the clock's today; phone
/// numbers are in the reserved 555-01xx range and emails are at example.com. Same seed and same day give the same data.
/// </summary>
public sealed partial class MockDataGenerator
{
    /// <summary>The one password every generated account uses.</summary>
    public const string DemoPassword = "Demo-pass-2026";

    private static readonly bool s_verbose = Environment.GetEnvironmentVariable("SM_SEED_VERBOSE") == "1";

    private readonly IServiceProvider _root;

    private Random _rng = null!;
    private IServiceProvider _sp = null!;
    private DataContext _context = null!;
    private MutableDateService _clock = null!;
    private UserContextModel _caller = null!;
    private readonly Dictionary<Guid, Guid> _managerByFacility = [];
    private readonly Dictionary<Guid, Guid> _userByClinician = [];
    private readonly Dictionary<Guid, string> _nameByClinician = [];
    private readonly Dictionary<DisciplineConstants, List<Guid>> _cliniciansByDiscipline = [];

    public MockDataGenerator(IServiceProvider root)
    {
        _root = root;
    }

    private T Get<T>() where T : notnull => _sp.GetRequiredService<T>();

    private void SignIn(Guid userId) => _caller.UserId = userId;

    /// <summary>Runs one step as a person; a rule the data trips (a shift just taken, a requirement not met) is part of the simulation, not a failure.</summary>
    private static async Task Try(Func<Task> step)
    {
        try
        {
            await step();
        }
        catch (Exception exception) when (exception is Nullref.Common.ModelBases.Exceptions.EntityExistsException
            or Nullref.Common.ModelBases.Exceptions.EntityInUseException
            or Nullref.Common.ModelBases.Exceptions.RequestValidationException
            or Nullref.Common.ModelBases.Exceptions.EntityNotFoundException)
        {
            // Set SM_SEED_VERBOSE=1 to see which rules the simulation tripped (they are expected, but invisible otherwise).
            if (s_verbose)
                Console.Error.WriteLine($"  (rule) {exception.GetType().Name}: {exception.Message}");
        }
    }

    public async Task<MockDataSummary> Generate(MockDataOptions? options = null)
    {
        options ??= new MockDataOptions();
        _rng = new Random(options.Seed);
        using var scope = _root.CreateScope();
        _sp = scope.ServiceProvider;
        _context = Get<DataContext>();
        _clock = _sp.GetRequiredService<MutableDateService>();
        _caller = Get<UserContextModel>();
        await ClearDatabase();

        var now = _clock.CurrentDate;
        var today = now.Date;
        // Shifts are posted a week ahead, so start a week before the first day of history.
        _clock.Set(today.AddDays(-(options.PastDays + 7)).AddHours(5));

        var summary = new MockDataSummary { Password = DemoPassword };
        var passwordHash = PasswordHasher.Hash(DemoPassword);
        var admin = new AppUser { Email = "admin@example.com", DisplayName = "Agency Admin", Role = UserRoleConstants.Admin, PasswordHash = passwordHash };
        _context.AddItem(admin);
        await _context.SaveChangesAsync();
        SignIn(admin.Id);
        summary.Accounts.Add($"{admin.Email} (Admin)");

        foreach (var (email, name, role) in new[]
        {
            ("scheduler@example.com", "Sam Scheduler", UserRoleConstants.Scheduler),
            ("accounts@example.com", "Alex Accounts", UserRoleConstants.AccountManager),
            ("viewer@example.com", "Vic Viewer", UserRoleConstants.Viewer),
        })
        {
            await Get<IUserService>().Create(new CreateUserModel { Email = email, DisplayName = name, Role = role, Password = DemoPassword });
            summary.Accounts.Add($"{email} ({role})");
        }

        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        var facilityIds = await CreateFacilities(admin.Id, summary);
        Progress(elapsed, "facilities, units and rate cards");
        await CreateClinicians(options.Clinicians, facilityIds, passwordHash, today, summary);
        Progress(elapsed, "clinicians");
        await CreatePreferences(admin.Id, facilityIds);
        Progress(elapsed, "favourites and blocks");

        // Months of older history go straight to the database in their final state; only the recent weeks run through the services.
        await GenerateHistory(HistoryStart(today), today.AddDays(-(options.PastDays - 6)), facilityIds);
        Progress(elapsed, "six months of history");

        // Four weeks of activity: simulate each day of history, then leave the future posted.
        for (var day = today.AddDays(-options.PastDays); day <= today; day = day.AddDays(1))
        {
            var phases = new List<string>();
            async Task Time(string phase, Func<Task> step)
            {
                var phaseClock = System.Diagnostics.Stopwatch.StartNew();
                await step();
                phases.Add($"{phase} {phaseClock.Elapsed.TotalSeconds:N1}s");
            }

            _clock.Set(day.AddHours(5));
            await Time("lifecycle", RunLifecycleJob);
            await Time("post", () => PostShiftsFor(day.AddDays(7), facilityIds));
            await Time("demand", GenerateDemand);
            await Time("accept", AcceptRequests);
            await Time("work", () => Work(day, day == today, now));
            if (day < today)
            {
                _clock.Set(day.AddDays(1));
                await Time("lifecycle2", RunLifecycleJob);
            }
            Console.Error.WriteLine($"        {string.Join(", ", phases)}");

            // Everything is saved by now and the generator keeps only ids, so drop what the context tracks: it otherwise grows all run.
            _context.ChangeTracker.Clear();
            Progress(elapsed, $"simulated {day:yyyy-MM-dd}");
        }

        async Task Step(string name, Func<Task> step)
        {
            await step();
            Progress(elapsed, name);
        }

        await Step("future shifts posted", async () =>
        {
            for (var day = today.AddDays(8); day <= today.AddDays(options.FutureDays + 1); day = day.AddDays(1))
                await PostShiftsFor(day, facilityIds);
        });
        await Step("showcase statuses", () => ShowcaseStatuses(now));

        _clock.Set(now);
        await Step("final demand, accept, lifecycle", async () =>
        {
            await GenerateDemand();
            await AcceptRequests();
            await RunLifecycleJob();
        });

        await Step("history reliability", RecalculateHistoryReliability);
        await Step("persona shift", () => SeedPersonaShift(now));
        await Step("float pool", () => SeedFloatPool(today));
        await Step("earnings", () => SeedEarnings(now));
        await Step("swaps", () => SeedSwaps(now));
        await Step("credential documents", () => SeedCredentialDocuments(now));
        await Step("shift day", () => SeedShiftDay(now));
        await Step("sign-off", () => SeedSignOff(now));
        await Step("demo anchors", () => SeedDemoAnchors(now));
        await Step("escalation", SeedEscalation);
        await Step("demo night", () => SeedDemoNight(now));
        await Step("value", () => SeedValue(today));
        await Step("compliance", () => SeedCompliance(today));
        Progress(elapsed, "baselines and budgets");
        await Summarise(summary);
        return summary;
    }

    /// <summary>Deletes every row in every table (keeping the migrations history) so each run starts from a fresh database.</summary>
    private async Task ClearDatabase()
    {
        if (_context.Database.IsRelational())
        {
            var tables = await _context.Database
                .SqlQuery<string>($"SELECT quote_ident(schemaname) || '.' || quote_ident(tablename) AS \"Value\" FROM pg_tables WHERE schemaname NOT IN ('pg_catalog', 'information_schema') AND tablename <> '__ef_migration'")
                .ToListAsync();
            if (tables.Count > 0)
#pragma warning disable EF1002
                await _context.Database.ExecuteSqlRawAsync($"TRUNCATE TABLE {string.Join(", ", tables)} RESTART IDENTITY CASCADE");
#pragma warning restore EF1002
        }
        else
        {
            await _context.Database.EnsureDeletedAsync();
            await _context.Database.EnsureCreatedAsync();
        }

        _context.ChangeTracker.Clear();
    }

    /// <summary>Progress on stderr,
    private static void Progress(System.Diagnostics.Stopwatch elapsed, string step)
        => Console.Error.WriteLine($"[{elapsed.Elapsed.TotalSeconds,6:N1}s] {step}");

    private async Task<List<Guid>> CreateFacilities(Guid adminId, MockDataSummary summary)
    {
        var ids = new List<Guid>();
        var index = 0;
        foreach (var seed in MockDataCatalog.Facilities)
        {
            index++;
            SignIn(adminId);
            var facility = await Get<IFacilityService>().Create(new SaveFacilityModel
            {
                Name = seed.Name, City = seed.City, State = seed.State, TimeZoneId = seed.TimeZoneId, Latitude = seed.Latitude, Longitude = seed.Longitude,
                ClaimMode = seed.ClaimMode, ContactEmail = $"scheduling{index}@example.com",
                FacilityCancelFeeAmount = 100m + 25m * (index % 3), ClinicianCancelWindowHours = 24, FacilityCancelWindowHours = 24,
            });
            ids.Add(facility.FacilityId);
            foreach (var (name, type) in seed.Units)
            {
                await Get<IFacilityService>().AddUnit(facility.FacilityId, new SaveFacilityUnitModel { Name = name, UnitType = type });
                summary.Units++;
            }

            // A rate card per discipline and shift type, from a base rate that varies by facility and discipline.
            foreach (var discipline in new[] { DisciplineConstants.RegisteredNurse, DisciplineConstants.LicensedPracticalNurse, DisciplineConstants.RespiratoryTherapist, DisciplineConstants.PhysicalTherapist })
                foreach (var (shiftType, premium) in new[] { (ShiftTypeConstants.Day, 0m), (ShiftTypeConstants.Evening, 4m), (ShiftTypeConstants.Night, 8m) })
                {
                    var pay = (discipline switch { DisciplineConstants.RegisteredNurse => 46m, DisciplineConstants.LicensedPracticalNurse => 32m, DisciplineConstants.RespiratoryTherapist => 41m, _ => 44m }) + premium + index;
                    await Get<IRateCardService>().Create(facility.FacilityId, new SaveRateCardModel
                    {
                        Discipline = discipline, ShiftType = shiftType, PayRate = pay, BillRate = Math.Round(pay * 1.42m, 2), EffectiveFrom = new NodaTime.LocalDate(2026, 1, 1),
                    });
                }

            var managerEmail = $"manager{index}@example.com";
            var manager = await Get<IUserService>().Create(new CreateUserModel
            {
                Email = managerEmail, DisplayName = $"{seed.City} Manager", Role = UserRoleConstants.FacilityManager, Password = DemoPassword, FacilityId = facility.FacilityId,
            });
            _managerByFacility[facility.FacilityId] = manager.UserId;
            summary.Accounts.Add($"{managerEmail} (FacilityManager, {seed.Name})");
        }

        summary.Facilities = ids.Count;
        summary.TimeZones = MockDataCatalog.Facilities.Select(x => x.TimeZoneId).Distinct().Count();
        return ids;
    }

    private async Task CreateClinicians(int count, List<Guid> facilityIds, string passwordHash, DateTime today, MockDataSummary summary)
    {
        var todayDate = DateOnly.FromDateTime(today);
        var unitTypes = Enum.GetValues<UnitTypeConstants>().Where(x => x != UnitTypeConstants.Unknown).ToArray();
        foreach (var discipline in Enum.GetValues<DisciplineConstants>().Where(x => x != DisciplineConstants.Unknown))
            _cliniciansByDiscipline[discipline] = [];

        for (var i = 0; i < count; i++)
        {
            var seed = MockDataCatalog.Facilities[_rng.Next(MockDataCatalog.Facilities.Length)];
            var roll = _rng.NextDouble();
            var discipline = roll < 0.70 ? DisciplineConstants.RegisteredNurse : roll < 0.78 ? DisciplineConstants.LicensedPracticalNurse : roll < 0.90 ? DisciplineConstants.RespiratoryTherapist : DisciplineConstants.PhysicalTherapist;
            var first = MockDataCatalog.FirstNames[_rng.Next(MockDataCatalog.FirstNames.Length)];
            var last = MockDataCatalog.LastNames[_rng.Next(MockDataCatalog.LastNames.Length)];
            var email = $"{first}.{last}{i}@example.com".ToLowerInvariant();

            var user = new AppUser { Email = email, DisplayName = $"{first} {last}", Role = UserRoleConstants.Clinician, PasswordHash = passwordHash };
            var clinician = new Clinician
            {
                AppUserId = user.Id, FirstName = first, LastName = last, Email = email, Phone = MockDataCatalog.Phone(i), Npi = $"19{10000000 + i}",
                Discipline = discipline, HomeState = seed.State, HomePostalCode = $"{10000 + i * 7 % 89999}",
                HomeLatitude = seed.Latitude + (_rng.NextDouble() - 0.5) * 0.7, HomeLongitude = seed.Longitude + (_rng.NextDouble() - 0.5) * 0.7,
                TravelRadiusMiles = 20 + _rng.Next(0, 56), TimeZoneId = seed.TimeZoneId,
                SmsOptedIn = i % 5 != 0, // four clinicians in five agreed to texts; the consent history is written below
            };
            // Seven in ten have the app installed, so push has somewhere to go.
            if (i % 10 < 7)
                _context.AddItem(new DeviceToken { AppUserId = user.Id, Token = $"demo-device-token-{i:0000}-{Guid.NewGuid():N}", Platform = i % 2 == 0 ? DevicePlatformConstants.Android : DevicePlatformConstants.Ios });
            _nameByClinician[clinician.Id] = $"{first} {last}";
            AddConsentHistory(clinician, i);
            _context.AddItem(user);
            _context.AddItem(clinician);
            _userByClinician[clinician.Id] = user.Id;
            _cliniciansByDiscipline[discipline].Add(clinician.Id);

            // A license (a multistate one for some clinicians in compact states), certifications and an exclusion check.
            var nurse = discipline is DisciplineConstants.RegisteredNurse or DisciplineConstants.LicensedPracticalNurse;
            var multistate = nurse && MockDataCatalog.CompactStates.Contains(seed.State) && _rng.NextDouble() < 0.5;
            if (_rng.NextDouble() < 0.97)
            {
                var expires = todayDate.AddDays(_rng.NextDouble() < 0.06 ? _rng.Next(-20, 15) : _rng.Next(60, 800));
                _context.AddItem(new ClinicianCredentialSnapshot
                {
                    ClinicianId = clinician.Id, CredentialType = multistate ? CredentialTypeConstants.MultistateLicense : CredentialTypeConstants.StateLicense,
                    Discipline = discipline, State = seed.State, ExpiresOn = expires, Status = expires < todayDate ? CredentialStatusConstants.Expired : CredentialStatusConstants.Current,
                });
            }

            foreach (var (certification, chance) in new[] { (CertificationConstants.Bls, 0.97), (CertificationConstants.Acls, 0.72), (CertificationConstants.Pals, 0.35), (CertificationConstants.Nrp, 0.22), (CertificationConstants.Tncc, 0.25) })
            {
                if (_rng.NextDouble() >= chance)
                    continue;
                var expires = todayDate.AddDays(_rng.NextDouble() < 0.05 ? _rng.Next(-30, 10) : _rng.NextDouble() < 0.12 ? _rng.Next(11, 90) : _rng.Next(90, 700)); // about one in nine runs out within 90 days, for the expiry radar
                _context.AddItem(new ClinicianCredentialSnapshot
                {
                    ClinicianId = clinician.Id, CredentialType = CredentialTypeConstants.Certification, Certification = certification, ExpiresOn = expires,
                    Status = expires < todayDate ? CredentialStatusConstants.Expired : CredentialStatusConstants.Current,
                });
            }

            var exclusionRoll = _rng.NextDouble();
            _context.AddItem(new ClinicianCredentialSnapshot
            {
                ClinicianId = clinician.Id, CredentialType = CredentialTypeConstants.ExclusionCheck,
                Status = exclusionRoll < 0.98 ? CredentialStatusConstants.Current : exclusionRoll < 0.992 ? CredentialStatusConstants.Pending : CredentialStatusConstants.Excluded,
            });

            foreach (var unitType in unitTypes.OrderBy(_ => _rng.Next()).Take(_rng.Next(1, 4)))
                _context.AddItem(new ClinicianUnitExperience { ClinicianId = clinician.Id, UnitType = unitType, Years = _rng.Next(0, 16) });

            if (_rng.NextDouble() < 0.30)
                foreach (var day in new[] { DayOfWeekConstants.Monday, DayOfWeekConstants.Tuesday, DayOfWeekConstants.Wednesday, DayOfWeekConstants.Thursday, DayOfWeekConstants.Friday }.Where(_ => _rng.NextDouble() < 0.7))
                    _context.AddItem(new ClinicianAvailability { ClinicianId = clinician.Id, Kind = AvailabilityKindConstants.Weekly, DayOfWeek = day, StartMinuteOfDay = 360, EndMinuteOfDay = 1440 });
        }

        await _context.SaveChangesAsync();
        summary.Clinicians = count;
        // Clinician logins are generated names, so list one: without it nobody knows which email can open the clinician screens.
        var firstClinician = await _context.Clinician.AsNoTracking().OrderBy(x => x.Email).Select(x => x.Email).FirstOrDefaultAsync();
        if (firstClinician is not null)
            summary.Accounts.Add($"{firstClinician} (Clinician)");
        _ = facilityIds;
    }

    /// <summary>A few favourites and blocks per facility, added by each facility's manager.</summary>
    private async Task CreatePreferences(Guid adminId, List<Guid> facilityIds)
    {
        foreach (var facilityId in facilityIds)
        {
            SignIn(_managerByFacility[facilityId]);
            var nurses = _cliniciansByDiscipline[DisciplineConstants.RegisteredNurse];
            foreach (var clinicianId in nurses.OrderBy(_ => _rng.Next()).Take(6))
                await Get<IFacilityPreferenceService>().AddFavorite(facilityId, new AddFacilityFavoriteModel { ClinicianId = clinicianId });
            foreach (var clinicianId in nurses.OrderBy(_ => _rng.Next()).Take(2))
                await Get<IFacilityPreferenceService>().AddBlock(facilityId, new AddFacilityBlockModel { ClinicianId = clinicianId, Reason = "Mock data: scheduling conflict history" });
        }

        SignIn(adminId);
    }

    private static DisciplineConstants[] DisciplinesFor(UnitTypeConstants unit) => unit switch
    {
        UnitTypeConstants.Icu or UnitTypeConstants.Er => [DisciplineConstants.RegisteredNurse, DisciplineConstants.RegisteredNurse, DisciplineConstants.RespiratoryTherapist],
        UnitTypeConstants.Nicu or UnitTypeConstants.Pediatrics => [DisciplineConstants.RegisteredNurse, DisciplineConstants.RespiratoryTherapist],
        UnitTypeConstants.Rehab => [DisciplineConstants.PhysicalTherapist, DisciplineConstants.LicensedPracticalNurse],
        UnitTypeConstants.MedSurg => [DisciplineConstants.RegisteredNurse, DisciplineConstants.LicensedPracticalNurse],
        _ => [DisciplineConstants.RegisteredNurse],
    };

    /// <summary>Each facility's manager posts a handful of shifts for <paramref name="date"/>; a few are hard to fill and carry an incentive, a few stay drafts.</summary>
    private async Task PostShiftsFor(DateTime date, List<Guid> facilityIds)
    {
        var day = new NodaTime.LocalDate(date.Year, date.Month, date.Day);
        foreach (var facilityId in facilityIds)
        {
            var units = await _context.FacilityUnit.AsNoTracking().Where(x => x.FacilityId == facilityId).ToListAsync();
            SignIn(_managerByFacility[facilityId]);
            for (var n = _rng.Next(2, 6); n > 0; n--)
            {
                var unit = units[_rng.Next(units.Count)];
                var discipline = DisciplinesFor(unit.UnitType)[_rng.Next(DisciplinesFor(unit.UnitType).Length)];
                var type = _rng.Next(3);
                var (startHour, hours) = type == 0 ? (7, 12) : type == 1 ? (15, 8) : (19, 12);
                var start = day.At(new NodaTime.LocalTime(startHour, 0));
                var hard = _rng.NextDouble() < 0.12;

                await Try(async () => await Get<IShiftService>().Create(new SaveShiftModel
                {
                    FacilityId = facilityId, FacilityUnitId = unit.Id, Discipline = discipline, Start = start, End = start.PlusHours(hours),
                    UnpaidBreakMinutes = hours >= 12 ? 30 : 0,
                    IncentiveAmount = hard ? _rng.Next(10, 26) : 0, IncentiveNote = hard ? "Hard to fill: short notice" : null,
                    Post = _rng.NextDouble() > 0.04,
                }));
            }
        }
    }

    /// <summary>Most open shifts attract someone: a few random clinicians of the right discipline are tried and the eligible ones claim or ask.</summary>
    private async Task GenerateDemand()
    {
        var eligibility = Get<IEligibilityService>();
        var now = _clock.CurrentDate;
        var open = await _context.Shift.AsNoTracking().WithFacilityAndUnit()
            .Where(x => x.Status == ShiftStatusConstants.Open && x.StartTimestamp > now)
            .OrderBy(x => x.StartTimestamp)
            .ToListAsync();

        foreach (var shift in open)
        {
            // Each shift is evaluated on at most two simulated days: re-checking every open shift daily dominated the run time.
            _demandAttempts.TryGetValue(shift.Id, out var attempts);
            if (attempts >= 2)
                continue;
            _demandAttempts[shift.Id] = attempts + 1;

            if (_rng.NextDouble() > 0.85)
                continue;

            var pool = _cliniciansByDiscipline[shift.Discipline];
            var candidates = pool.OrderBy(_ => _rng.Next()).Take(12).ToList();
            var results = await eligibility.EvaluateMany(shift, candidates);
            var eligible = candidates.Where(x => results[x].IsEligible).ToList();
            if (eligible.Count == 0)
                continue;

            // Most eligible clinicians open the shift before anyone acts on it; the funnel counts that.
            foreach (var viewer in eligible.Where(_ => _rng.NextDouble() < 0.55).Take(6))
                AddView(viewer, shift.Id, now);

            if (shift.ClaimMode == ClaimModeConstants.InstantBook)
            {
                AddView(eligible[0], shift.Id, now);
                SignIn(_userByClinician[eligible[0]]);
                await Try(async () => await Get<IBookingService>().Claim(shift.Id));
                continue;
            }

            foreach (var clinicianId in eligible.Take(2))
            {
                AddView(clinicianId, shift.Id, now);
                SignIn(_userByClinician[clinicianId]);
                await Try(async () => await Get<IBookingService>().Request(shift.Id, new RequestShiftModel { Note = "Available and happy to help." }));
            }
        }

        await _context.SaveChangesAsync(); // the views recorded above
    }

    private readonly Dictionary<Guid, int> _demandAttempts = [];

    private readonly HashSet<(Guid ClinicianId, Guid ShiftId, DateOnly Day)> _simViewed = [];

    /// <summary>Records that the clinician opened the shift on the simulated day (once a day, like the real endpoint).</summary>
    private void AddView(Guid clinicianId, Guid shiftId, DateTime now)
    {
        var at = _clock.CurrentDate;
        _ = now;
        var day = DateOnly.FromDateTime(at);
        if (_simViewed.Add((clinicianId, shiftId, day)))
            _context.AddItem(new ShiftView { ClinicianId = clinicianId, ShiftId = shiftId, ViewedOn = day, ViewedTimestamp = at });
    }

    /// <summary>Facility managers accept the top-ranked request on most shifts that have one.</summary>
    private async Task AcceptRequests()
    {
        var shiftIds = await _context.ShiftRequest.AsNoTracking()
            .Where(x => x.Status == ShiftRequestStatusConstants.Pending)
            .Select(x => x.ShiftId).Distinct().ToListAsync();

        foreach (var shiftId in shiftIds)
        {
            if (_rng.NextDouble() > 0.9)
                continue;

            var facilityId = await _context.Shift.AsNoTracking().Where(x => x.Id == shiftId).Select(x => x.FacilityId).FirstAsync();
            SignIn(_managerByFacility[facilityId]);
            await Try(async () =>
            {
                var requests = await Get<IBookingService>().ListRequests(shiftId);
                var best = requests.FirstOrDefault(x => x.Status == ShiftRequestStatusConstants.Pending && x.StillEligible);
                if (best is not null)
                    await Get<IBookingService>().Accept(shiftId, best.RequestId);
            });
        }
    }

    /// <summary>
    /// The day's bookings play out: most clinicians check in on time, some late, a few cancel inside the window, a few never show (the
    /// sweep marks those). On the last day the clock stops at "now", so shifts under way stay in progress and later ones stay filled.
    /// </summary>
    private async Task Work(DateTime day, bool isToday, DateTime now)
    {
        var bookings = await _context.Booking.AsNoTracking()
            .Include(x => x.Shift)
            .Where(x => x.Status == BookingStatusConstants.Confirmed && x.Shift.StartTimestamp >= day && x.Shift.StartTimestamp < day.AddDays(1))
            .OrderBy(x => x.Shift.StartTimestamp)
            .ToListAsync();

        foreach (var booking in bookings)
        {
            var start = booking.Shift.StartTimestamp;
            var end = booking.Shift.EndTimestamp;
            if (isToday && start > now)
                continue;

            var userId = _userByClinician[booking.ClinicianId];
            var roll = _rng.NextDouble();
            if (roll < 0.04 && !isToday)
            {
                _clock.Set(start.AddHours(-6));
                SignIn(userId);
                await Try(async () => await Get<IBookingService>().CancelByClinician(booking.Id, new CancelBookingModel { Reason = CancellationReasonConstants.ClinicianUnavailable }));
                continue;
            }

            if (roll < 0.07)
                continue;

            var late = roll < 0.13;
            _clock.Set(Earlier(start.AddMinutes(late ? 25 : -10), isToday, now));
            SignIn(userId);
            await Try(async () => await Get<IBookingService>().CheckIn(booking.Id, new SaveCheckPointModel()));
            if (isToday && end > now)
                continue;

            _clock.Set(Earlier(end.AddMinutes(10), isToday, now));
            await Try(async () => await Get<IBookingService>().CheckOut(booking.Id, new SaveCheckPointModel()));
            await Rate(booking);
        }
    }

    private static DateTime Earlier(DateTime candidate, bool isToday, DateTime now) => isToday && candidate > now ? now : candidate;

    private async Task Rate(Booking booking)
    {
        if (_rng.NextDouble() < 0.7)
        {
            var facilityId = booking.Shift.FacilityId;
            SignIn(_managerByFacility[facilityId]);
            await Try(async () => await Get<IRatingService>().Create(booking.Id, new SaveRatingModel { Stars = _rng.NextDouble() < 0.8 ? _rng.Next(4, 6) : _rng.Next(2, 4) }));
        }

        if (_rng.NextDouble() < 0.6)
        {
            SignIn(_userByClinician[booking.ClinicianId]);
            await Try(async () => await Get<IRatingService>().Create(booking.Id, new SaveRatingModel { Stars = _rng.Next(3, 6) }));
        }
    }

    /// <summary>
    /// Makes sure the demo data has the statuses the random simulation only reaches by luck of the time of day: a shift under way right
    /// now (a clinician checked in, <c>InProgress</c> / <c>CheckedIn</c>), an open shift its facility cancelled (<c>Cancelled</c>), and a
    /// booked shift its facility cancelled (<c>Cancelled</c> / <c>CancelledByFacility</c>). Uses the first instant-book facility that has an
    /// eligible nurse nearby, and the real services.
    /// </summary>
    private async Task ShowcaseStatuses(DateTime now)
    {
        var facilities = await _context.Facility.AsNoTracking().Where(x => x.ClaimMode == ClaimModeConstants.InstantBook).OrderBy(x => x.Name).ToListAsync();
        foreach (var facility in facilities)
        {
            // Prefer a med-surg unit (BLS only, so most nurses qualify); otherwise the first unit by name.
            var units = await _context.FacilityUnit.AsNoTracking().Where(x => x.FacilityId == facility.Id).OrderBy(x => x.Name).ToListAsync();
            var unit = units.FirstOrDefault(x => x.UnitType == UnitTypeConstants.MedSurg) ?? units.FirstOrDefault();
            if (unit is null)
                continue;

            var zone = NodaTime.DateTimeZoneProviders.Tzdb[facility.TimeZoneId];
            var nowLocal = NodaTime.LocalDateTime.FromDateTime(now).InUtc().WithZone(zone).LocalDateTime;

            // A shift that started two hours ago: drafted and posted the day before, booked, and the clinician checked in.
            var started = new NodaTime.LocalDateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, 0).PlusHours(-2);
            if (await PostAndBook(facility, unit, started, now.AddDays(-1)) is not { } underWay)
                continue;

            _clock.Set(DateTime.SpecifyKind(started.InZoneLeniently(zone).ToDateTimeUtc(), DateTimeKind.Utc).AddMinutes(-5));
            SignIn(underWay.UserId);
            await Try(async () => await Get<IBookingService>().CheckIn(underWay.BookingId, new SaveCheckPointModel()));

            // An open shift the facility changes its mind about, and a booked one it cancels inside its window.
            var tomorrow = new NodaTime.LocalDateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, 7, 0).PlusDays(1);
            _clock.Set(now.AddDays(-1));
            SignIn(_managerByFacility[facility.Id]);
            await Try(async () =>
            {
                var open = await Get<IShiftService>().Create(NewShift(facility, unit, tomorrow.PlusDays(2), post: true));
                await Get<IShiftService>().Cancel(open.ShiftId, new CancelShiftModel { Reason = CancellationReasonConstants.FacilityNoLongerNeeded });
            });

            if (await PostAndBook(facility, unit, tomorrow, now) is { } booked)
            {
                SignIn(_managerByFacility[facility.Id]);
                await Try(async () => await Get<IShiftService>().Cancel(booked.ShiftId, new CancelShiftModel { Reason = CancellationReasonConstants.FacilityCensusLow }));
            }

            return;
        }
    }

    private static SaveShiftModel NewShift(Facility facility, FacilityUnit unit, NodaTime.LocalDateTime start, bool post) => new()
    {
        FacilityId = facility.Id, FacilityUnitId = unit.Id, Discipline = DisciplineConstants.RegisteredNurse, Start = start, End = start.PlusHours(12),
        UnpaidBreakMinutes = 30, Post = post,
    };

    /// <summary>
    /// Drafts a shift as the facility's manager at <paramref name="postedAt"/>, and only if some nurse is eligible for it posts it and books
    /// that nurse. Null (and the draft cancelled) when nobody qualifies, so no stray open shift is left behind.
    /// </summary>
    private async Task<(Guid ShiftId, Guid BookingId, Guid UserId)?> PostAndBook(Facility facility, FacilityUnit unit, NodaTime.LocalDateTime start, DateTime postedAt)
    {
        _clock.Set(postedAt);
        SignIn(_managerByFacility[facility.Id]);
        (Guid ShiftId, Guid BookingId, Guid UserId)? result = null;
        await Try(async () =>
        {
            var draft = await Get<IShiftService>().Create(NewShift(facility, unit, start, post: false));
            var entity = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == draft.ShiftId);
            var candidates = _cliniciansByDiscipline[DisciplineConstants.RegisteredNurse].ToList(); // clinicians live near their own facility, so try them all
            var results = await Get<IEligibilityService>().EvaluateMany(entity, candidates);
            var clinicianId = candidates.FirstOrDefault(x => results[x].IsEligible);
            if (clinicianId == Guid.Empty)
            {
                if (s_verbose)
                    Console.Error.WriteLine($"  (showcase) nobody near {facility.Name} is eligible");
                await Get<IShiftService>().Cancel(draft.ShiftId, new CancelShiftModel { Reason = CancellationReasonConstants.Other });
                return;
            }

            await Get<IShiftService>().Post(draft.ShiftId);
            SignIn(_userByClinician[clinicianId]);
            var booking = await Get<IBookingService>().Claim(draft.ShiftId);
            result = (draft.ShiftId, booking.BookingId, _userByClinician[clinicianId]);
        });
        return result;
    }

    private async Task RunLifecycleJob()
        => await ActivatorUtilities.CreateInstance<ShiftLifecycleJob>(_sp, new SkipAutoSignOff()).Process();

    /// <summary>
    /// The real sweep signs off every unsigned history booking one at a time (a save and an audit write each), which dominated the run.
    /// <see cref="SeedSignOff"/> applies the same rule in bulk at the end, so the simulated days skip it.
    /// </summary>
    private sealed class SkipAutoSignOff : Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Services.ISignOffCloser
    {
        public Task<int> AutoSign() => Task.FromResult(0);
    }

    private async Task Summarise(MockDataSummary summary)
    {
        // GroupBy then ToDictionaryAsync is not translatable: project the counts, then build the dictionary in memory.
        summary.ShiftsByStatus = (await _context.Shift.AsNoTracking().GroupBy(x => x.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync())
            .ToDictionary(x => x.Key, x => x.Count);
        summary.Shifts = summary.ShiftsByStatus.Values.Sum();
        summary.ShiftsWithIncentive = await _context.Shift.AsNoTracking().CountAsync(x => x.IncentiveAmount > 0);
        summary.BookingsByStatus = (await _context.Booking.AsNoTracking().GroupBy(x => x.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync())
            .ToDictionary(x => x.Key, x => x.Count);
        summary.ReliabilityEvents = await _context.ReliabilityEvent.AsNoTracking().CountAsync();
        summary.Ratings = await _context.ShiftRating.AsNoTracking().CountAsync();
        summary.Notifications = await _context.NotificationLog.AsNoTracking().CountAsync();
        summary.Anchors = [.. _anchors];
    }

    /// <summary>
    /// What each clinician agreed to, and when: opted-in clinicians have one grant (in the app); one in ten of the others agreed and then
    /// replied STOP, and the rest never opted in. Dated in the weeks before the history starts.
    /// </summary>
    private void AddConsentHistory(Clinician clinician, int i)
    {
        if (string.IsNullOrEmpty(clinician.Phone)) return;
        var agreed = DateTime.SpecifyKind(_clock.CurrentDate.AddDays(-75 - i % 20), DateTimeKind.Utc);

        if (clinician.SmsOptedIn || i % 10 == 0)
            _context.AddItem(new ContactConsent { ClinicianId = clinician.Id, Channel = NotificationChannelConstants.Sms, Granted = true, DisclosureVersion = "sms-2026-10", Phone = clinician.Phone, Source = ConsentSourceConstants.App, RecordedTimestamp = agreed });
        if (!clinician.SmsOptedIn && i % 10 == 0)
            _context.AddItem(new ContactConsent { ClinicianId = clinician.Id, Channel = NotificationChannelConstants.Sms, Granted = false, DisclosureVersion = "sms-2026-10", Phone = clinician.Phone, Source = ConsentSourceConstants.Keyword, RecordedTimestamp = agreed.AddDays(20) });
    }
}
