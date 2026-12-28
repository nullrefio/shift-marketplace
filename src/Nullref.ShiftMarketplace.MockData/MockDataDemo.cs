using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Utilities;
using Nullref.ShiftMarketplace.Infrastructure;

namespace Nullref.ShiftMarketplace.MockData;

public sealed partial class MockDataGenerator
{
    private const string DemoFacilityName = "Cedar Ridge Health";
    private const string MidEscalationFacilityName = "Pacific Coast Regional";

    /// <summary>The persona's sign-in; the website's demo accounts list (<c>lib/demoAccounts.ts</c>) names the same address.</summary>
    public const string DemoClinicianEmail = "demo.nurse@example.com";

    /// <summary>The ICU nurse the product video follows, chosen by <see cref="SeedPersonaShift"/>; empty until then.</summary>
    private Guid _persona;

    private readonly List<string> _anchors = [];

    private static NodaTime.LocalDateTime LocalNow(DateTime utc, string zoneId)
    {
        var local = NodaTime.Instant.FromDateTimeUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).InZone(NodaTime.DateTimeZoneProviders.Tzdb[zoneId]).LocalDateTime;
        return new NodaTime.LocalDateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute);
    }

    /// <summary>
    /// Picks the persona and books her on a Cedar Ridge Health ICU shift that starts 20 minutes after the seed (check-in opens 30 minutes before the start, so she can
    /// check in at once). She is the text-opted-in ICU nurse who lives nearest to the facility and has the most worked shifts still waiting for payroll, so she also has
    /// pay ready for instant pay. Runs before the earnings, swap and pool seeds so they treat her as the demo clinician.
    /// </summary>
    private async Task SeedPersonaShift(DateTime now)
    {
        var facility = await _context.Facility.AsNoTracking().FirstOrDefaultAsync(x => x.Name == DemoFacilityName);
        var unit = facility is null ? null : await _context.FacilityUnit.AsNoTracking().FirstOrDefaultAsync(x => x.FacilityId == facility.Id && x.UnitType == UnitTypeConstants.Icu);
        if (facility is null || unit is null)
            return;

        var window = now.AddDays(-EarningsRules.PayrollLagDays - 7);
        var payable = (await _context.Booking.AsNoTracking()
                .Where(b => b.Status == BookingStatusConstants.Completed && b.WorkerSource == WorkerSourceConstants.Agency && b.Shift.EndTimestamp > window && b.Shift.EndTimestamp < now.AddDays(-1)
                    && b.Shift.EndTimestamp > now.AddDays(-EarningsRules.PayrollLagDays))
                .GroupBy(b => b.ClinicianId).Select(g => new { Id = g.Key, N = g.Count() }).ToListAsync())
            .ToDictionary(x => x.Id, x => x.N);
        var busy = (await _context.Booking.AsNoTracking()
                .Where(b => b.Status == BookingStatusConstants.Confirmed && b.Shift.StartTimestamp > now.AddHours(-14) && b.Shift.StartTimestamp < now.AddDays(7))
                .Select(b => b.ClinicianId).Distinct().ToListAsync()).ToHashSet();
        var ranked = (await _context.Clinician.AsNoTracking()
                .Where(c => c.Discipline == DisciplineConstants.RegisteredNurse && c.IsActive && c.SmsOptedIn && c.Phone != null && c.HomeLatitude != null && c.Email != null).ToListAsync())
            .Where(c => !busy.Contains(c.Id)
                && (GeoDistance.MilesOrNull(c.HomeLatitude, c.HomeLongitude, facility.Latitude, facility.Longitude) ?? double.MaxValue) <= Math.Min(c.TravelRadiusMiles, 30))
            .OrderByDescending(c => payable.GetValueOrDefault(c.Id)).ThenBy(c => c.Id).Take(12).Select(c => c.Id).ToList();
        if (ranked.Count == 0)
        {
            _anchors.Add("No persona: nobody near Cedar Ridge Health has text consent and pay waiting.");
            return;
        }

        _clock.Set(now.AddDays(-1));
        SignIn(_managerByFacility[facility.Id]);
        var start = LocalNow(now.AddMinutes(20), facility.TimeZoneId);
        Guid? shiftId = null;
        await Try(async () => shiftId = (await Get<IShiftService>().Create(NewShift(facility, unit, start, post: false))).ShiftId);
        if (shiftId is not { } id)
            return;

        var entity = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == id);
        // Few nurses qualify for an ICU shift that starts in 20 minutes (license, BLS and ACLS, availability), so the persona is prepared rather than hoped for.
        var chosen = Guid.Empty;
        foreach (var candidate in ranked)
        {
            await MakeEligible(candidate, facility, entity.FacilityUnitId);
            var results = await Get<IEligibilityService>().EvaluateMany(entity, [candidate]);
            if (!results[candidate].IsEligible)
                continue;
            chosen = candidate;
            break;
        }
        if (chosen == Guid.Empty)
        {
            await Get<IShiftService>().Cancel(id, new CancelShiftModel { Reason = CancellationReasonConstants.Other });
            _anchors.Add("No persona: none of the nearby nurses is eligible for the Cedar Ridge Health ICU.");
            _clock.Set(now);
            return;
        }

        await Try(async () => await Get<IShiftService>().Post(id));
        SignIn(_userByClinician[chosen]);
        await Try(async () => await Get<IBookingService>().Request(id, new RequestShiftModel { Note = "I can be there." }));
        _clock.Set(now.AddHours(-20));
        SignIn(_managerByFacility[facility.Id]);
        await Try(async () =>
        {
            var request = (await Get<IBookingService>().ListRequests(id)).FirstOrDefault(x => x.Status == ShiftRequestStatusConstants.Pending);
            if (request is not null)
                await Get<IBookingService>().Accept(id, request.RequestId);
        });
        _clock.Set(now);

        if (!await _context.Booking.AnyAsync(b => b.ShiftId == id && b.ClinicianId == chosen && b.Status == BookingStatusConstants.Confirmed))
        {
            _anchors.Add("No persona: the booking for the shift starting in 20 minutes did not go through.");
            return;
        }

        _persona = chosen;
        // A fixed login so the site's /demo page (and the product video) can sign in as her without looking anyone up.
        await _context.Clinician.Where(x => x.Id == chosen).ExecuteUpdateAsync(s => s.SetProperty(x => x.Email, DemoClinicianEmail));
        await _context.AppUser.Where(x => x.Id == _userByClinician[chosen]).ExecuteUpdateAsync(s => s.SetProperty(x => x.Email, DemoClinicianEmail));
        var persona = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == chosen);
        _anchors.Add($"Persona C: {persona.FirstName} {persona.LastName} ({persona.Email}), ICU nurse booked at {facility.Name} from {start:yyyy-MM-dd HH:mm} local (20 minutes after the seed); {payable.GetValueOrDefault(chosen)} worked shifts waiting for payroll.");
        _context.ChangeTracker.Clear();
    }

    /// <summary>
    /// Gives a candidate what an ICU shift at the facility asks for: a current license in its state, BLS and ACLS, a clean exclusion check, years in the ICU, weekly availability
    /// that does not rule the shift out, and no block there. Demo data only: it makes the persona reliable, it does not touch anyone else.
    /// </summary>
    private async Task MakeEligible(Guid clinicianId, Facility facility, Guid unitId)
    {
        var today = DateOnly.FromDateTime(_clock.CurrentDate);
        var unitType = await _context.FacilityUnit.AsNoTracking().Where(x => x.Id == unitId).Select(x => x.UnitType).FirstAsync();
        var replaced = new[] { CredentialTypeConstants.StateLicense, CredentialTypeConstants.MultistateLicense, CredentialTypeConstants.Certification, CredentialTypeConstants.ExclusionCheck };
        await _context.ClinicianCredentialSnapshot.Where(x => x.ClinicianId == clinicianId && replaced.Contains(x.CredentialType)
            && (x.CredentialType != CredentialTypeConstants.Certification || x.Certification == CertificationConstants.Bls || x.Certification == CertificationConstants.Acls)).ExecuteDeleteAsync();
        _context.AddItem(new ClinicianCredentialSnapshot { ClinicianId = clinicianId, CredentialType = CredentialTypeConstants.StateLicense, Discipline = DisciplineConstants.RegisteredNurse, State = facility.State, ExpiresOn = today.AddDays(500), Status = CredentialStatusConstants.Current });
        foreach (var certification in new[] { CertificationConstants.Bls, CertificationConstants.Acls })
            _context.AddItem(new ClinicianCredentialSnapshot { ClinicianId = clinicianId, CredentialType = CredentialTypeConstants.Certification, Certification = certification, ExpiresOn = today.AddDays(400), Status = CredentialStatusConstants.Current });
        _context.AddItem(new ClinicianCredentialSnapshot { ClinicianId = clinicianId, CredentialType = CredentialTypeConstants.ExclusionCheck, Status = CredentialStatusConstants.Current });
        await _context.ClinicianAvailability.Where(x => x.ClinicianId == clinicianId).ExecuteDeleteAsync();
        await _context.FacilityClinicianBlock.Where(x => x.ClinicianId == clinicianId && x.FacilityId == facility.Id).ExecuteDeleteAsync();
        var experience = await _context.ClinicianUnitExperience.FirstOrDefaultAsync(x => x.ClinicianId == clinicianId && x.UnitType == unitType);
        if (experience is null)
            _context.AddItem(new ClinicianUnitExperience { ClinicianId = clinicianId, UnitType = unitType, Years = 6 });
        else if (experience.Years < 6)
            experience.Years = 6;
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
    }

    /// <summary>
    /// The video's open shift: a Cedar Ridge Health ICU night more than a day away, posted at the seed with the experience asked for raised until at most eight nurses
    /// qualify (the persona among them). It runs after the escalation seed so its offer is the last text the persona received: a reply YES books it.
    /// </summary>
    private async Task SeedDemoNight(DateTime now)
    {
        var cedar = await _context.Facility.AsNoTracking().FirstOrDefaultAsync(x => x.Name == DemoFacilityName);
        var cedarUnit = cedar is null ? null : await _context.FacilityUnit.AsNoTracking().FirstOrDefaultAsync(x => x.FacilityId == cedar.Id && x.UnitType == UnitTypeConstants.Icu);
        if (cedar is not null && cedarUnit is not null)
        {
            // The first 19:00 local that is more than a day away.
            var earliest = LocalNow(now.AddHours(26), cedar.TimeZoneId);
            var night = new NodaTime.LocalDateTime(earliest.Year, earliest.Month, earliest.Day, 19, 0);
            if (night < earliest)
                night = night.PlusDays(1);

            // A couple of minutes after everything else, so this is unambiguously the last offer the persona received ("Reply YES" answers the last one).
            _clock.Set(now.AddMinutes(2));
            SignIn(_managerByFacility[cedar.Id]);
            var model = NewShift(cedar, cedarUnit, night, post: false);
            model.IncentiveAmount = 0;
            Guid? shiftId = null;
            await Try(async () => shiftId = (await Get<IShiftService>().Create(model)).ShiftId);
            if (shiftId is { } id)
            {
                // The video's one-reply story: a text reply YES books this night shift straight away (the facility's other shifts keep its request mode).
                await _context.Shift.Where(x => x.Id == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.ClaimMode, ClaimModeConstants.InstantBook));
                var nurses = _cliniciansByDiscipline[DisciplineConstants.RegisteredNurse].ToList();
                var years = 0;
                var eligible = await EligibleNow(id, nurses);
                for (var next = 1; next <= 10 && eligible.Count > 8; next++)
                {
                    model.MinimumUnitExperienceYears = next;
                    SignIn(_managerByFacility[cedar.Id]);
                    await Try(async () => await Get<IShiftService>().Update(id, model));
                    var narrower = await EligibleNow(id, nurses);
                    if (_persona != Guid.Empty && !narrower.Contains(_persona))
                        break;
                    eligible = narrower;
                    years = next;
                }

                model.MinimumUnitExperienceYears = years;
                SignIn(_managerByFacility[cedar.Id]);
                await Try(async () => await Get<IShiftService>().Update(id, model));
                await Try(async () => await Get<IShiftService>().Post(id));
                _anchors.Add($"Open shift: {cedar.Name} ICU night {night:yyyy-MM-dd HH:mm} local, posted at the seed, needs {years}+ years in the unit; {eligible.Count} eligible nurses{(_persona != Guid.Empty && eligible.Contains(_persona) ? ", the persona among them" : "")}.");
            }
        }
        _clock.Set(now);
        _context.ChangeTracker.Clear();
    }

    /// <summary>
    /// The rest of the video's story: at Pacific Coast Regional, an ICU day shift posted three and a half hours ago that is already past the
    /// first escalation steps. Runs before the escalation seed, which records the steps already due. The Cedar Ridge Health night is <see cref="SeedDemoNight"/>.
    /// </summary>
    private async Task SeedDemoAnchors(DateTime now)
    {
        var coast = await _context.Facility.AsNoTracking().FirstOrDefaultAsync(x => x.Name == MidEscalationFacilityName);
        var coastUnit = coast is null ? null : await _context.FacilityUnit.AsNoTracking().FirstOrDefaultAsync(x => x.FacilityId == coast.Id && x.UnitType == UnitTypeConstants.Icu);
        if (coast is not null && coastUnit is not null)
        {
            var begins = LocalNow(now.AddHours(20), coast.TimeZoneId);
            var day = new NodaTime.LocalDateTime(begins.Year, begins.Month, begins.Day, begins.Hour, 0);
            _clock.Set(now.AddHours(-3.5));
            SignIn(_managerByFacility[coast.Id]);
            await Try(async () =>
            {
                var created = await Get<IShiftService>().Create(NewShift(coast, coastUnit, day, post: true));
                _anchors.Add($"Mid-escalation shift: {coast.Name} ICU {day:yyyy-MM-dd HH:mm} local, posted 3.5 hours before the seed ({created.ShiftId}).");
            });
            _clock.Set(now);
        }

        _context.ChangeTracker.Clear();
    }

    private async Task<List<Guid>> EligibleNow(Guid shiftId, List<Guid> clinicians)
    {
        var entity = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == shiftId);
        var results = await Get<IEligibilityService>().EvaluateMany(entity, clinicians);
        return clinicians.Where(x => results[x].IsEligible).ToList();
    }
}
