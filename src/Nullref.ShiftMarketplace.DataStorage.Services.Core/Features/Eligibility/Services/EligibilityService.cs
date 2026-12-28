using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;

public interface IEligibilityService
{
    /// <summary>Clinician side: the open shifts this clinician is eligible for, favourites first, then by start.</summary>
    [QueryMethod("ListForMe")]
    Task<PaginatedResponseModel<ShiftModel, ShiftsForMeFilterModel>> ListShiftsForMe(ShiftsForMeFilterModel paging);

    /// <summary>Clinician side: which requirements of one shift the caller meets.</summary>
    [QueryMethod("ExplainMine")]
    Task<EligibilityResultModel> ExplainOwn(Guid shiftId);

    /// <summary>Agency staff: why a clinician was (or was not) offered a shift.</summary>
    [QueryMethod]
    Task<EligibilityResultModel> Explain(Guid shiftId, Guid clinicianId);

    /// <summary>Facility side: who could work this shift.</summary>
    [QueryMethod]
    Task<List<EligibleClinicianModel>> ListEligibleClinicians(Guid shiftId);

    // Internal (no CQRS attribute): the claim, request, notification and re-check paths all go through these.
    Task<EligibilityResult> Evaluate(Guid shiftId, Guid clinicianId);
    Task<Dictionary<Guid, EligibilityResult>> EvaluateMany(DbEntity.Shift shift, IReadOnlyCollection<Guid> clinicianIds);
}

/// <summary>
/// The one eligibility service: the clinician-side "shifts for me" query, the facility-side "who could work this"
/// query and the claim, notification and re-check paths all run the same pure core, <see cref="EligibilityRules.Evaluate"/>.
/// Credentials come only from <see cref="ICredentialStatusProvider"/>.
/// </summary>
[ScopedLifetime]
public class EligibilityService : ServiceBase, IEligibilityService
{

    private readonly ICredentialStatusProvider _credentials;
    private readonly ICompactRegistry _compacts;

    public EligibilityService(IServiceConfiguration serviceConfiguration, ICredentialStatusProvider credentials, ICompactRegistry compacts)
        : base(serviceConfiguration)
    {
        _credentials = credentials.ThrowIfArgumentNull();
        _compacts = compacts.ThrowIfArgumentNull();
    }

    public async Task<PaginatedResponseModel<ShiftModel, ShiftsForMeFilterModel>> ListShiftsForMe(ShiftsForMeFilterModel paging)
    {
        paging.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();
        var clinician = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == clinicianId);
        var now = _dateService.CurrentDate;

        // The cheap rules run in SQL first, so the set the engine looks at is every shift the clinician could plausibly take, never "the first N
        // open shifts of the discipline": right discipline, still open and in the future, active facility, not blocked, not overlapping a booking,
        // and a facility inside a box around home that contains the travel radius (a facility or home without coordinates is never excluded,
        // matching the distance rule). The engine below then makes the exact decision, so this can only ever be a superset of the answer.
        var candidates = _context.Shift
            .AsNoTracking()
            .WithFacilityAndUnit()
            .Where(x => x.Status == ShiftStatusConstants.Open && x.StartTimestamp > now && x.Discipline == clinician.Discipline && x.Facility.IsActive)
            .Where(x => !_context.FacilityClinicianBlock.Any(b => b.ClinicianId == clinicianId && b.FacilityId == x.FacilityId))
            .Where(x => !_context.Booking.Any(b => b.ClinicianId == clinicianId && b.ShiftId != x.Id
                && (b.Status == BookingStatusConstants.Confirmed || b.Status == BookingStatusConstants.CheckedIn || b.Status == BookingStatusConstants.Completed)
                && b.Shift.StartTimestamp < x.EndTimestamp && b.Shift.EndTimestamp > x.StartTimestamp));

        if (clinician.HomeLatitude is { } homeLatitude && clinician.HomeLongitude is { } homeLongitude)
        {
            // Escalation can widen the radius for one shift, so the box is as large as the widest open shift allows.
            var widest = await _context.Shift.AsNoTracking().Where(x => x.Status == ShiftStatusConstants.Open).Select(x => (int?)x.RadiusBoostPercent).MaxAsync() ?? 0;
            var box = GeoDistance.BoundingBox(homeLatitude, homeLongitude, (int)Math.Ceiling(clinician.TravelRadiusMiles * (1 + widest / 100.0)));
            candidates = candidates.Where(x => x.Facility.Latitude == null || x.Facility.Longitude == null
                || (x.Facility.Latitude >= box.MinLatitude && x.Facility.Latitude <= box.MaxLatitude
                    && x.Facility.Longitude >= box.MinLongitude && x.Facility.Longitude <= box.MaxLongitude));
        }

        var shifts = await candidates.OrderBy(x => x.StartTimestamp).ToListAsync();

        var experience = await _context.ClinicianUnitExperience.AsNoTracking().Where(x => x.ClinicianId == clinicianId).ToListAsync();
        var availability = await _context.ClinicianAvailability.AsNoTracking().Where(x => x.ClinicianId == clinicianId).ToListAsync();
        var credentials = (await _credentials.GetCredentials([clinicianId]))[clinicianId];
        var slots = await ActiveSlots(clinicianId, now);
        var facilityIds = shifts.Select(x => x.FacilityId).Distinct().ToList();
        var blocked = (await _context.FacilityClinicianBlock.AsNoTracking().Where(x => x.ClinicianId == clinicianId && facilityIds.Contains(x.FacilityId)).Select(x => x.FacilityId).ToListAsync()).ToHashSet();
        var favorites = (await _context.FacilityFavorite.AsNoTracking().Where(x => x.ClinicianId == clinicianId && facilityIds.Contains(x.FacilityId)).Select(x => x.FacilityId).ToListAsync()).ToHashSet();
        var likedFacilities = (await _context.ClinicianFavoriteFacility.AsNoTracking().Where(x => x.ClinicianId == clinicianId && facilityIds.Contains(x.FacilityId)).Select(x => x.FacilityId).ToListAsync()).ToHashSet();
        var shiftIds = shifts.Select(x => x.Id).ToList();
        var requests = await _context.ShiftRequest.AsNoTracking().Where(x => x.ClinicianId == clinicianId && shiftIds.Contains(x.ShiftId)).ToDictionaryAsync(x => x.ShiftId, x => x.Status);

        var result = new List<ShiftModel>();
        foreach (var shift in shifts)
        {
            var evaluation = EligibilityRules.Evaluate(clinician, experience, availability, shift.ToFacts(), credentials, slots, blocked.Contains(shift.FacilityId), _compacts);
            if (!evaluation.IsEligible)
                continue;

            var model = shift.ToModel(caller.SeesBillRate(), caller.SeesPayRate());
            model.DistanceMiles = evaluation.DistanceMiles;
            model.IsFavorite = favorites.Contains(shift.FacilityId);
            model.IsFavoriteFacility = likedFacilities.Contains(shift.FacilityId);
            model.MyRequestStatus = requests.TryGetValue(shift.Id, out var status) ? status : null;
            result.Add(model);
        }

        // Facilities that favour the clinician first, then the clinician's own favourite facilities, then by start. Eligibility is decided per clinician in memory on the SQL-filtered set above, so the page is cut after it.
        var ordered = result.OrderByDescending(x => x.IsFavorite).ThenByDescending(x => x.IsFavoriteFacility).ThenBy(x => x.Start).ToList();
        return new PaginatedResponseModel<ShiftModel, ShiftsForMeFilterModel>
        {
            Query = paging,
            Items = ordered.ToPagedModel(paging),
            PageNumber = paging.PageNumber,
            PageSize = paging.PageSize,
            TotalItems = ordered.Count,
            Search = paging.Search,
            Order = paging.Order,
        };
    }

    public async Task<EligibilityResultModel> ExplainOwn(Guid shiftId)
    {
        await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();
        return ToModel(shiftId, clinicianId, await Evaluate(shiftId, clinicianId));
    }

    public async Task<EligibilityResultModel> Explain(Guid shiftId, Guid clinicianId)
    {
        await RequirePermission(PermissionConstants.EligibilityExplain);
        return ToModel(shiftId, clinicianId, await Evaluate(shiftId, clinicianId));
    }

    public async Task<List<EligibleClinicianModel>> ListEligibleClinicians(Guid shiftId)
    {
        var caller = await RequirePermission(PermissionConstants.ShiftView);
        var seesHome = RolePermissions.IsStaff(caller.Role);
        await GetVisibleShift(shiftId);

        var shift = await LoadShift(shiftId);
        var candidates = await _context.Clinician.AsNoTracking()
            .Where(x => x.IsActive && x.Discipline == shift.Discipline)
            .ToListAsync();

        var results = await EvaluateMany(shift, candidates.Select(x => x.Id).ToList());
        var favorites = (await _context.FacilityFavorite.AsNoTracking().Where(x => x.FacilityId == shift.FacilityId).Select(x => x.ClinicianId).ToListAsync()).ToHashSet();
        var experience = await _context.ClinicianUnitExperience.AsNoTracking()
            .Where(x => x.UnitType == shift.FacilityUnit.UnitType).ToDictionaryAsync(x => x.ClinicianId, x => x.Years);

        return candidates
            .Where(x => results[x.Id].IsEligible)
            .OrderByDescending(x => favorites.Contains(x.Id)).ThenByDescending(x => x.ReliabilityScore).ThenBy(x => x.LastName)
            .Select(x => new EligibleClinicianModel
            {
                ClinicianId = x.Id,
                Name = $"{x.FirstName} {x.LastName}",
                IsFavorite = favorites.Contains(x.Id),
                ReliabilityScore = x.ReliabilityScore,
                DistanceMiles = results[x.Id].DistanceMiles,
                YearsInUnit = experience.TryGetValue(x.Id, out var years) ? years : null,
                HomeLatitude = seesHome ? x.HomeLatitude : null,
                HomeLongitude = seesHome ? x.HomeLongitude : null,
            })
            .ToList();
    }

    public async Task<EligibilityResult> Evaluate(Guid shiftId, Guid clinicianId)
    {
        var shift = await LoadShift(shiftId);
        return (await EvaluateMany(shift, [clinicianId]))[clinicianId];
    }

    public async Task<Dictionary<Guid, EligibilityResult>> EvaluateMany(DbEntity.Shift shift, IReadOnlyCollection<Guid> clinicianIds)
    {
        var ids = clinicianIds.Distinct().ToList();
        var facts = shift.ToFacts();

        var clinicians = await _context.Clinician.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var experience = (await _context.ClinicianUnitExperience.AsNoTracking().Where(x => ids.Contains(x.ClinicianId)).ToListAsync()).ToLookup(x => x.ClinicianId);
        var availability = (await _context.ClinicianAvailability.AsNoTracking().Where(x => ids.Contains(x.ClinicianId)).ToListAsync()).ToLookup(x => x.ClinicianId);
        var credentials = await _credentials.GetCredentials(ids);
        var blocked = (await _context.FacilityClinicianBlock.AsNoTracking().Where(x => x.FacilityId == shift.FacilityId && ids.Contains(x.ClinicianId)).Select(x => x.ClinicianId).ToListAsync()).ToHashSet();

        // Only bookings that could overlap this shift matter.
        var overlapping = (await _context.Booking.AsNoTracking().Active()
                .Where(x => ids.Contains(x.ClinicianId) && x.ShiftId != shift.Id && x.Shift.StartTimestamp < shift.EndTimestamp && x.Shift.EndTimestamp > shift.StartTimestamp)
                .Select(x => new { x.ClinicianId, Slot = new BookingSlot(x.ShiftId, x.Shift.StartTimestamp, x.Shift.EndTimestamp) })
                .ToListAsync())
            .ToLookup(x => x.ClinicianId, x => x.Slot);

        var results = new Dictionary<Guid, EligibilityResult>();
        foreach (var id in ids)
        {
            if (!clinicians.TryGetValue(id, out var clinician))
                throw new EntityNotFoundException(nameof(_context.Clinician));

            results[id] = EligibilityRules.Evaluate(
                clinician, experience[id].ToList(), availability[id].ToList(), facts,
                credentials.TryGetValue(id, out var list) ? list : [], overlapping[id].ToList(), blocked.Contains(id), _compacts);
        }

        return results;
    }

    private async Task<DbEntity.Shift> LoadShift(Guid shiftId)
        => await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstOrDefaultAsync(x => x.Id == shiftId).ThrowIfNotFoundAsync(nameof(_context.Shift));

    private async Task<List<BookingSlot>> ActiveSlots(Guid clinicianId, DateTime from)
        => await _context.Booking.AsNoTracking().Active()
            .Where(x => x.ClinicianId == clinicianId && x.Shift.EndTimestamp > from)
            .Select(x => new BookingSlot(x.ShiftId, x.Shift.StartTimestamp, x.Shift.EndTimestamp))
            .ToListAsync();

    private static EligibilityResultModel ToModel(Guid shiftId, Guid clinicianId, EligibilityResult result) => new()
    {
        ShiftId = shiftId,
        ClinicianId = clinicianId,
        IsEligible = result.IsEligible,
        Met = [.. result.Met],
        Unmet = result.Unmet.Select(x => new UnmetRequirementModel { Requirement = x.Requirement, Message = x.Message }).ToList(),
        DistanceMiles = result.DistanceMiles,
    };
}
