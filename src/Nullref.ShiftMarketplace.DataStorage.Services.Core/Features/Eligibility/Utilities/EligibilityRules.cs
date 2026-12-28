using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Utilities;

/// <summary>The shift as the eligibility rules need it.</summary>
public sealed record ShiftFacts(
    Guid ShiftId,
    Guid FacilityId,
    string? FacilityState,
    double? FacilityLatitude,
    double? FacilityLongitude,
    UnitTypeConstants UnitType,
    DisciplineConstants Discipline,
    DateTime StartUtc,
    DateTime EndUtc,
    string TimeZoneId,
    IReadOnlyCollection<CertificationConstants> RequiredCertifications,
    int MinimumUnitExperienceYears,
    int RadiusBoostPercent = 0)
{
    /// <summary>A clinician's travel radius for this shift: their own, larger by the percentage escalation has widened it by.</summary>
    public double EffectiveRadius(int travelRadiusMiles) => travelRadiusMiles * (1 + RadiusBoostPercent / 100.0);
}

/// <summary>An active booking's time slot, for the overlap rule.</summary>
public sealed record BookingSlot(Guid ShiftId, DateTime StartUtc, DateTime EndUtc);

public sealed record UnmetRequirement(EligibilityRequirementConstants Requirement, string Message);

public sealed class EligibilityResult
{
    public List<EligibilityRequirementConstants> Met { get; } = [];
    public List<UnmetRequirement> Unmet { get; } = [];
    public double? DistanceMiles { get; set; }

    /// <summary>The date the credentials were judged on: the last day the shift touches, in the facility's zone.</summary>
    public DateOnly CredentialsCheckedOn { get; set; }

    /// <summary>The credentials that were valid on <see cref="CredentialsCheckedOn"/>. The booking stores these (compliance export).</summary>
    public List<CredentialStatusModel> ValidCredentials { get; } = [];

    public bool IsEligible => Unmet.Count == 0;
}

/// <summary>
/// The pure core of the eligibility engine (decision D5): a clinician is eligible only if they meet <b>every</b> requirement
/// on the shift's date. No database, no clock, no I/O; everything it needs is passed in, so each rule is tested on its own.
/// Credential rules are judged on the <b>shift's</b> date, never today's: a license valid today but expired by the shift fails.
/// </summary>
public static class EligibilityRules
{
    public static EligibilityResult Evaluate(
        DbEntity.Clinician clinician,
        IReadOnlyCollection<DbEntity.ClinicianUnitExperience> experience,
        IReadOnlyCollection<DbEntity.ClinicianAvailability> availability,
        ShiftFacts shift,
        IReadOnlyCollection<CredentialStatusModel> credentials,
        IReadOnlyCollection<BookingSlot> bookings,
        bool blockedByFacility,
        ICompactRegistry compacts)
    {
        var result = new EligibilityResult();
        var zone = DateTimeZoneProviders.Tzdb[shift.TimeZoneId];
        var localStart = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.StartUtc), zone);
        var localEnd = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.EndUtc), zone);
        // Credentials must hold through the last day the shift touches (expiry only moves one way).
        var lastDate = localEnd.Date.ToDateOnly();

        void Check(EligibilityRequirementConstants requirement, bool ok, string message)
        {
            if (ok) result.Met.Add(requirement);
            else result.Unmet.Add(new UnmetRequirement(requirement, message));
        }

        Check(EligibilityRequirementConstants.ClinicianActive, clinician.IsActive, "The clinician is not active.");
        Check(EligibilityRequirementConstants.Discipline, clinician.Discipline == shift.Discipline, $"The shift needs a {Label(shift.Discipline).ToLowerInvariant()}; the clinician is a {Label(clinician.Discipline).ToLowerInvariant()}.");
        Check(EligibilityRequirementConstants.Blocked, !blockedByFacility, "The facility has blocked this clinician.");

        var years = experience.FirstOrDefault(x => x.UnitType == shift.UnitType)?.Years ?? 0;
        Check(EligibilityRequirementConstants.UnitExperience, years >= shift.MinimumUnitExperienceYears,
            $"The shift needs {shift.MinimumUnitExperienceYears} year(s) in {shift.UnitType}; the clinician has {years}.");

        CheckLicense(clinician, shift, credentials, compacts, lastDate, Check);
        CheckCertifications(shift, credentials, lastDate, Check);
        CheckExclusion(credentials, Check);

        var overlapping = bookings.FirstOrDefault(x => x.ShiftId != shift.ShiftId && x.StartUtc < shift.EndUtc && x.EndUtc > shift.StartUtc);
        Check(EligibilityRequirementConstants.Overlap, overlapping is null, "The clinician is already booked at an overlapping time.");

        result.CredentialsCheckedOn = lastDate;
        result.ValidCredentials.AddRange(credentials.Where(x => ValidOn(x, lastDate)));

        result.DistanceMiles = GeoDistance.MilesOrNull(clinician.HomeLatitude, clinician.HomeLongitude, shift.FacilityLatitude, shift.FacilityLongitude);
        // Unknown distance does not fail the rule: a missing coordinate is a data gap, not a failed requirement (recorded in AGENTS.md).
        Check(EligibilityRequirementConstants.Distance, result.DistanceMiles is null || result.DistanceMiles <= shift.EffectiveRadius(clinician.TravelRadiusMiles),
            $"The facility is {result.DistanceMiles:0} miles away; the travel radius is {shift.EffectiveRadius(clinician.TravelRadiusMiles):0.#}.");

        var availabilityProblem = AvailabilityProblem(clinician, availability, shift);
        Check(EligibilityRequirementConstants.Availability, availabilityProblem is null, availabilityProblem ?? string.Empty);

        return result;
    }

    /// <summary>A credential counts on a date only when it is Current and not expired on that date.</summary>
    public static bool ValidOn(CredentialStatusModel credential, DateOnly date)
        => credential.Status == CredentialStatusConstants.Current && (credential.ExpiresOn is null || credential.ExpiresOn >= date);

    /// <summary>The name a person reads: the enum's display name (ACLS, Registered nurse), not its identifier.</summary>
    private static string Label(Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.DisplayAttribute), false)
            .OfType<System.ComponentModel.DataAnnotations.DisplayAttribute>().FirstOrDefault()?.Name ?? value.ToString();

    private static void CheckLicense(
        DbEntity.Clinician clinician, ShiftFacts shift, IReadOnlyCollection<CredentialStatusModel> credentials,
        ICompactRegistry compacts, DateOnly date, Action<EligibilityRequirementConstants, bool, string> check)
    {
        var state = shift.FacilityState;
        if (string.IsNullOrWhiteSpace(state))
        {
            check(EligibilityRequirementConstants.License, false, "The facility has no state, so a license cannot be checked.");
            return;
        }

        bool Same(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        var direct = credentials.Any(x => x.CredentialType == CredentialTypeConstants.StateLicense
            && x.Discipline == shift.Discipline && Same(x.State, state) && ValidOn(x, date));

        // A multistate (compact) license is valid in a member state only when it was issued by the clinician's home state.
        var viaCompact = !direct && !string.IsNullOrWhiteSpace(clinician.HomeState)
            && credentials.Any(x => x.CredentialType == CredentialTypeConstants.MultistateLicense
                && x.Discipline == shift.Discipline && Same(x.State, clinician.HomeState) && ValidOn(x, date))
            && compacts.IsMultistateRoute(clinician.HomeState!, state, date);

        check(EligibilityRequirementConstants.License, direct || viaCompact,
            $"No {Label(shift.Discipline).ToLowerInvariant()} license valid in {state} on {date:yyyy-MM-dd} (directly or through a multistate license).");
    }

    private static void CheckCertifications(
        ShiftFacts shift, IReadOnlyCollection<CredentialStatusModel> credentials, DateOnly date,
        Action<EligibilityRequirementConstants, bool, string> check)
    {
        if (shift.RequiredCertifications.Count == 0)
        {
            check(EligibilityRequirementConstants.Certification, true, string.Empty);
            return;
        }

        var problems = new List<string>();
        foreach (var certification in shift.RequiredCertifications.Distinct())
        {
            var held = credentials.Where(x => x.CredentialType == CredentialTypeConstants.Certification && x.Certification == certification).ToList();
            if (held.Any(x => ValidOn(x, date)))
                continue;

            problems.Add(held.Count == 0 ? $"{Label(certification)} is not on file." : $"{Label(certification)} is not current on {date:yyyy-MM-dd}.");
        }

        check(EligibilityRequirementConstants.Certification, problems.Count == 0, string.Join(" ", problems));
    }

    private static void CheckExclusion(IReadOnlyCollection<CredentialStatusModel> credentials, Action<EligibilityRequirementConstants, bool, string> check)
    {
        var checks = credentials.Where(x => x.CredentialType == CredentialTypeConstants.ExclusionCheck).ToList();
        // Fails closed: with no exclusion check on file, the clinician is not cleared.
        var message = checks.Count == 0 ? "No exclusion check is on file."
            : checks.Any(x => x.Status == CredentialStatusConstants.Excluded) ? "The clinician appears on an exclusion list."
            : "The exclusion check is not clear (it needs manual review).";
        check(EligibilityRequirementConstants.Exclusion,
            checks.Count > 0 && checks.All(x => x.Status == CredentialStatusConstants.Current), message);
    }

    /// <summary>Null when the clinician can work the shift; otherwise why not. Weekly windows are in the clinician's zone.</summary>
    private static string? AvailabilityProblem(DbEntity.Clinician clinician, IReadOnlyCollection<DbEntity.ClinicianAvailability> availability, ShiftFacts shift)
    {
        var blackout = availability.FirstOrDefault(x => x.Kind == AvailabilityKindConstants.Blackout
            && x.BlackoutStartTimestamp < shift.EndUtc && x.BlackoutEndTimestamp > shift.StartUtc);
        if (blackout is not null)
            return "The clinician has marked this time unavailable.";

        var windows = availability.Where(x => x.Kind == AvailabilityKindConstants.Weekly).ToList();
        if (windows.Count == 0)
            return null;

        var zone = DateTimeZoneProviders.Tzdb[clinician.TimeZoneId];
        var start = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.StartUtc), zone);
        var end = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.EndUtc), zone);

        for (var day = start.Date; day <= end.Date; day = day.PlusDays(1))
        {
            var from = day == start.Date ? start.TimeOfDay.Hour * 60 + start.TimeOfDay.Minute : 0;
            var to = day == end.Date ? end.TimeOfDay.Hour * 60 + end.TimeOfDay.Minute : 1440;
            if (to <= from)
                continue;

            var dayOfWeek = (DayOfWeekConstants)(int)day.DayOfWeek;
            if (!windows.Any(x => x.DayOfWeek == dayOfWeek && x.StartMinuteOfDay <= from && x.EndMinuteOfDay >= to))
                return $"The shift is outside the clinician's weekly availability on {day:yyyy-MM-dd}.";
        }

        return null;
    }
}
