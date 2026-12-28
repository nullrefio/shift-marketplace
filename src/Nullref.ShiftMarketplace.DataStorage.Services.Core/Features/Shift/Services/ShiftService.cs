using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Services;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Services;

public interface IShiftService
{
    [QueryMethod]
    Task<PaginatedResponseModel<ShiftModel, ShiftFilterModel>> List(ShiftFilterModel filter);
    [QueryMethod("Find")]
    Task<ShiftModel> Get(Guid shiftId);
    [CommandMethod]
    Task<ShiftModel> Create(SaveShiftModel model);
    [CommandMethod]
    Task<List<ShiftModel>> BulkCreate(BulkCreateShiftModel model);
    [CommandMethod]
    Task<ShiftModel> Update(Guid shiftId, SaveShiftModel model);
    [CommandMethod]
    Task<ShiftModel> AddIncentive(Guid shiftId, AddIncentiveModel model);
    [CommandMethod]
    Task<ShiftModel> Post(Guid shiftId);
    [CommandMethod]
    Task<ShiftModel> Cancel(Guid shiftId, CancelShiftModel model);
}

/// <summary>
/// Posting shifts. A facility user posts only for their own facility (anything else is a 404); agency staff post for any.
/// Rates default from the rate card on the shift's local date; only agency staff can override them, and a facility can only add a visible
/// incentive (D8). Posting moves a draft to Open and fans the offer out to eligible clinicians (step 9). A clinician reads a shift only if
/// they are eligible for it or booked on it.
/// </summary>
[ScopedLifetime]
public class ShiftService : ServiceBase, IShiftService
{
    public const int MinimumHours = 1;
    public const int MaximumHours = 24;

    private readonly IShiftOfferService _offers;
    private readonly IEligibilityService _eligibility;
    private readonly IBookingService _bookings;

    public ShiftService(IServiceConfiguration serviceConfiguration, IShiftOfferService offers, IEligibilityService eligibility, IBookingService bookings)
        : base(serviceConfiguration)
    {
        _offers = offers.ThrowIfArgumentNull();
        _eligibility = eligibility.ThrowIfArgumentNull();
        _bookings = bookings.ThrowIfArgumentNull();
    }

    public async Task<PaginatedResponseModel<ShiftModel, ShiftFilterModel>> List(ShiftFilterModel filter)
    {
        filter.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftView);
        var query = (await VisibleShifts()).WithFacilityAndUnit()
            .WhereNotNull(filter.FacilityId, facilityId => x => x.FacilityId == facilityId)
            .WhereNotNull(filter.Status, status => x => x.Status == status)
            .WhereNotNull(filter.Discipline, discipline => x => x.Discipline == discipline);
        if (filter.From is not null || filter.To is not null)
        {
            // From and To are dates on the facility's wall clock, so the window is cut per time zone (a shift's own zone), not once in UTC.
            var zones = await query.Select(x => x.TimeZoneId).Distinct().ToListAsync();
            query = query.Where(ShiftDateFilter.LocalDateRange(zones, filter.From, filter.To));
        }

        var page = await query
            .Mapper(filter, x => x.ToModel(caller.SeesBillRate(), caller.SeesPayRate()))
            .ApplySort()
            .ToPagedModel(_context);
        await FillBookingAndRequests(page.Items);
        return page;
    }

    public async Task<ShiftModel> Get(Guid shiftId)
    {
        var caller = await GetCaller();

        if (caller.Role == UserRoleConstants.Clinician)
            return await GetForClinician(caller, shiftId);

        await RequirePermission(PermissionConstants.ShiftView);
        await GetVisibleShift(shiftId);
        var entity = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == shiftId);
        var model = entity.ToModel(caller.SeesBillRate(), caller.SeesPayRate());
        await FillBookingAndRequests([model]);
        return model;
    }

    public async Task<ShiftModel> Create(SaveShiftModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftPost);
        var facility = await GetVisibleFacility(model.FacilityId);
        var unit = await UnitOf(facility.Id, model.FacilityUnitId);

        var entity = await Build(caller, facility, unit, model.Discipline, model.Start, model.End, model.UnpaidBreakMinutes,
            model.RequiredCertifications, model.MinimumUnitExperienceYears, model.BillRate, model.PayRate, model.IncentiveAmount, model.IncentiveNote, model.Notes, model.Post);
        _context.AddItem(entity);
        await _context.SaveChangesAsync();

        if (model.Post)
            await _offers.NotifyEligibleClinicians(entity.Id);

        return await Reload(entity.Id, caller);
    }

    public async Task<List<ShiftModel>> BulkCreate(BulkCreateShiftModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftPost);
        var facility = await GetVisibleFacility(model.FacilityId);
        var unit = await UnitOf(facility.Id, model.FacilityUnitId);

        var created = new List<DbEntity.Shift>();
        foreach (var day in model.Days.Distinct().OrderBy(x => x))
        {
            var start = day.At(model.StartTime);
            var end = (model.EndTime > model.StartTime ? day : day.PlusDays(1)).At(model.EndTime);
            for (var position = 0; position < model.Positions; position++)
            {
                created.Add(await Build(caller, facility, unit, model.Discipline, start, end, model.UnpaidBreakMinutes,
                    model.RequiredCertifications, model.MinimumUnitExperienceYears, null, null, model.IncentiveAmount, model.IncentiveNote, null, model.Post));
            }
        }

        // One SaveChanges: the whole grid is posted or none of it.
        _context.Shift.AddRange(created);
        await _context.SaveChangesAsync();

        if (model.Post)
            foreach (var shift in created)
                await _offers.NotifyEligibleClinicians(shift.Id);

        var ids = created.Select(x => x.Id).ToList();
        var shifts = await _context.Shift.AsNoTracking().WithFacilityAndUnit().Where(x => ids.Contains(x.Id)).OrderBy(x => x.StartTimestamp).ToListAsync();
        return shifts.Select(x => x.ToModel(caller.SeesBillRate(), caller.SeesPayRate())).ToList();
    }

    public async Task<ShiftModel> Update(Guid shiftId, SaveShiftModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftPost);
        var existing = await GetVisibleShift(shiftId);
        if (model.FacilityId != existing.FacilityId)
            throw new RequestValidationException(nameof(model.FacilityId), "A shift cannot move to another facility.");

        var shift = await _context.Shift.FirstAsync(x => x.Id == shiftId);
        await EnsureEditable(shift);

        var facility = await GetVisibleFacility(shift.FacilityId);
        var unit = await UnitOf(facility.Id, model.FacilityUnitId);
        var rebuilt = await Build(caller, facility, unit, model.Discipline, model.Start, model.End, model.UnpaidBreakMinutes,
            model.RequiredCertifications, model.MinimumUnitExperienceYears, model.BillRate, model.PayRate, model.IncentiveAmount, model.IncentiveNote, model.Notes, false);

        shift.FacilityUnitId = rebuilt.FacilityUnitId;
        shift.Discipline = rebuilt.Discipline;
        shift.StartTimestamp = rebuilt.StartTimestamp;
        shift.EndTimestamp = rebuilt.EndTimestamp;
        shift.TimeZoneId = rebuilt.TimeZoneId;
        shift.ShiftType = rebuilt.ShiftType;
        shift.UnpaidBreakMinutes = rebuilt.UnpaidBreakMinutes;
        shift.RequiredCertifications = rebuilt.RequiredCertifications;
        shift.MinimumUnitExperienceYears = rebuilt.MinimumUnitExperienceYears;
        shift.BillRate = rebuilt.BillRate;
        shift.PayRate = rebuilt.PayRate;
        shift.IncentiveAmount = rebuilt.IncentiveAmount;
        shift.IncentiveNote = rebuilt.IncentiveNote;
        shift.Notes = rebuilt.Notes;
        await _context.SaveChangesAsync();

        return await Reload(shiftId, caller);
    }

    public async Task<ShiftModel> AddIncentive(Guid shiftId, AddIncentiveModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftPost);
        await GetVisibleShift(shiftId);

        var shift = await _context.Shift.FirstAsync(x => x.Id == shiftId);
        if (shift.Status is not (ShiftStatusConstants.Draft or ShiftStatusConstants.Open))
            throw new EntityInUseException(nameof(_context.Shift));

        // A separate, visible line: the base rate is never touched (decision D8).
        shift.IncentiveAmount = model.IncentiveAmount;
        shift.IncentiveNote = model.IncentiveNote;
        await _context.SaveChangesAsync();

        // A richer shift is worth telling people about again (they were throttled out or passed it over).
        if (shift.Status == ShiftStatusConstants.Open)
            await _offers.NotifyEligibleClinicians(shiftId);

        return await Reload(shiftId, caller);
    }

    public async Task<ShiftModel> Post(Guid shiftId)
    {
        var caller = await RequirePermission(PermissionConstants.ShiftPost);
        await GetVisibleShift(shiftId);

        var shift = await _context.Shift.FirstAsync(x => x.Id == shiftId);
        if (shift.Status != ShiftStatusConstants.Draft)
            throw new EntityInUseException(nameof(_context.Shift));
        if (shift.StartTimestamp <= _dateService.CurrentDate)
            throw new RequestValidationException("Start", "A shift that has already started cannot be posted.");

        shift.Status = ShiftStatusConstants.Open;
        shift.PostedTimestamp = _dateService.CurrentDate;
        await _context.SaveChangesAsync();
        await _offers.NotifyEligibleClinicians(shiftId);

        return await Reload(shiftId, caller);
    }

    public async Task<ShiftModel> Cancel(Guid shiftId, CancelShiftModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftPost);
        await GetVisibleShift(shiftId);

        var shift = await _context.Shift.FirstAsync(x => x.Id == shiftId);
        if (shift.Status is ShiftStatusConstants.Completed or ShiftStatusConstants.Cancelled or ShiftStatusConstants.Unfilled or ShiftStatusConstants.InProgress)
            throw new EntityInUseException(nameof(_context.Shift));

        // A filled shift is a facility cancellation of a booking: the facility's window and fee rules apply (decision D9).
        if (shift.Status == ShiftStatusConstants.Filled)
            await _bookings.CancelByFacility(shiftId, model.Reason);
        else
        {
            shift.Status = ShiftStatusConstants.Cancelled;
            shift.CancelledTimestamp = _dateService.CurrentDate;
            shift.CancellationReason = model.Reason;
            await DeclinePendingRequests(shiftId);
            await _context.SaveChangesAsync();
        }

        return await Reload(shiftId, caller);
    }

    private async Task DeclinePendingRequests(Guid shiftId)
    {
        var pending = await _context.ShiftRequest.Where(x => x.ShiftId == shiftId && x.Status == ShiftRequestStatusConstants.Pending).ToListAsync();
        foreach (var request in pending)
        {
            request.Status = ShiftRequestStatusConstants.Declined;
            request.DecidedTimestamp = _dateService.CurrentDate;
        }
    }

    private async Task EnsureEditable(DbEntity.Shift shift)
    {
        if (shift.Status is not (ShiftStatusConstants.Draft or ShiftStatusConstants.Open))
            throw new EntityInUseException(nameof(_context.Shift));

        // An open shift with requests on it cannot change underneath the people who asked for it.
        if (await _context.ShiftRequest.AnyAsync(x => x.ShiftId == shift.Id && x.Status == ShiftRequestStatusConstants.Pending))
            throw new EntityInUseException(nameof(_context.ShiftRequest));
    }

    private async Task<DbEntity.FacilityUnit> UnitOf(Guid facilityId, Guid facilityUnitId)
    {
        var unit = await _context.FacilityUnit.AsNoTracking().FirstOrDefaultAsync(x => x.Id == facilityUnitId && x.FacilityId == facilityId)
            ?? throw new RequestValidationException(nameof(SaveShiftModel.FacilityUnitId), "That unit does not belong to the facility.");
        if (!unit.IsActive)
            throw new RequestValidationException(nameof(SaveShiftModel.FacilityUnitId), "That unit is not active.");
        return unit;
    }

    /// <summary>
    /// Builds a shift from facility-local times (decision D7): two instants plus the facility's zone, the rates from the rate card on the
    /// shift's local date (D8), and the unit's default certifications unless the caller gave their own.
    /// </summary>
    private async Task<DbEntity.Shift> Build(
        DbEntity.AppUser caller, DbEntity.Facility facility, DbEntity.FacilityUnit unit, DisciplineConstants discipline,
        LocalDateTime start, LocalDateTime end, int unpaidBreakMinutes, List<CertificationConstants>? certifications,
        int minimumExperience, decimal? billRate, decimal? payRate, decimal incentive, string? incentiveNote, string? notes, bool post)
    {
        if (!facility.IsActive)
            throw new RequestValidationException(nameof(SaveShiftModel.FacilityId), "The facility is not active.");

        var zone = DateTimeZoneProviders.Tzdb[facility.TimeZoneId];
        var startInstant = FacilityCalendar.ToInstant(start, zone);
        var endInstant = FacilityCalendar.ToInstant(end, zone);
        var hours = (endInstant - startInstant).TotalHours;
        if (hours < MinimumHours || hours > MaximumHours)
            throw new RequestValidationException(nameof(SaveShiftModel.End), $"A shift runs between {MinimumHours} and {MaximumHours} hours.");
        if (unpaidBreakMinutes >= hours * 60)
            throw new RequestValidationException(nameof(SaveShiftModel.UnpaidBreakMinutes), "The break is as long as the shift.");
        if (startInstant.ToDateTimeUtc() <= _dateService.CurrentDate)
            throw new RequestValidationException(nameof(SaveShiftModel.Start), "A shift must start in the future.");

        var shiftType = ShiftTypeOf(start.TimeOfDay);
        decimal bill, pay;
        if (billRate is not null && payRate is not null)
        {
            // Only agency staff set rates; a facility user would otherwise be setting what the clinician is paid.
            if (!RolePermissions.Has(caller.Role, PermissionConstants.RateCardManage))
                throw new ForbiddenException();
            bill = billRate.Value;
            pay = payRate.Value;
        }
        else
        {
            var date = start.Date.ToDateOnly();
            var card = await _context.RateCard.AsNoTracking()
                .Where(x => x.FacilityId == facility.Id && x.Discipline == discipline && x.ShiftType == shiftType
                    && x.EffectiveFrom <= date && (x.EffectiveTo == null || x.EffectiveTo >= date))
                .OrderByDescending(x => x.EffectiveFrom)
                .FirstOrDefaultAsync()
                ?? throw new RequestValidationException(nameof(SaveShiftModel.Discipline), $"There is no rate card for {discipline} {shiftType} shifts at this facility on that date.");
            bill = card.BillRate;
            pay = card.PayRate;
        }

        return new DbEntity.Shift
        {
            FacilityId = facility.Id,
            FacilityUnitId = unit.Id,
            Discipline = discipline,
            StartTimestamp = startInstant.ToDateTimeUtc(),
            EndTimestamp = endInstant.ToDateTimeUtc(),
            TimeZoneId = facility.TimeZoneId,
            ShiftType = shiftType,
            UnpaidBreakMinutes = unpaidBreakMinutes,
            RequiredCertifications = certifications is null ? [.. UnitCertificationDefaults.For(unit.UnitType, discipline)] : [.. certifications.Distinct()],
            MinimumUnitExperienceYears = minimumExperience,
            BillRate = bill,
            PayRate = pay,
            IncentiveAmount = incentive,
            IncentiveNote = incentive > 0 ? incentiveNote : null,
            ClaimMode = facility.ClaimMode,
            Status = post ? ShiftStatusConstants.Open : ShiftStatusConstants.Draft,
            Notes = notes,
            PostedTimestamp = post ? _dateService.CurrentDate : null,
        };
    }

    /// <summary>Day shifts start from 06:00, evening from 15:00, night from 21:00 (and before 06:00).</summary>
    public static ShiftTypeConstants ShiftTypeOf(LocalTime start)
        => start.Hour is >= 6 and < 15 ? ShiftTypeConstants.Day
            : start.Hour is >= 15 and < 21 ? ShiftTypeConstants.Evening
            : ShiftTypeConstants.Night;

    private async Task<ShiftModel> Reload(Guid shiftId, DbEntity.AppUser caller)
    {
        var entity = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == shiftId);
        var model = entity.ToModel(caller.SeesBillRate(), caller.SeesPayRate());
        await FillBookingAndRequests([model]);
        return model;
    }

    private async Task<ShiftModel> GetForClinician(DbEntity.AppUser caller, Guid shiftId)
    {
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();
        var shift = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstOrDefaultAsync(x => x.Id == shiftId).ThrowIfNotFoundAsync(nameof(_context.Shift));

        var booked = await _context.Booking.AsNoTracking().Active().AnyAsync(x => x.ShiftId == shiftId && x.ClinicianId == clinicianId);
        if (!booked && !(shift.Status == ShiftStatusConstants.Open && (await _eligibility.Evaluate(shiftId, clinicianId)).IsEligible))
            throw new EntityNotFoundException(nameof(_context.Shift));

        await RecordView(clinicianId, shiftId);
        var model = shift.ToModel(caller.SeesBillRate(), caller.SeesPayRate());
        model.MyRequestStatus = await _context.ShiftRequest.AsNoTracking().Where(x => x.ShiftId == shiftId && x.ClinicianId == clinicianId)
            .Select(x => (ShiftRequestStatusConstants?)x.Status).FirstOrDefaultAsync();
        return model;
    }

    /// <summary>Notes that the clinician opened the shift, once per day (the offer funnel counts people who looked, not page loads).</summary>
    private async Task RecordView(Guid clinicianId, Guid shiftId)
    {
        var now = _dateService.CurrentDate;
        var day = DateOnly.FromDateTime(now);
        if (await _context.ShiftView.AnyAsync(x => x.ClinicianId == clinicianId && x.ShiftId == shiftId && x.ViewedOn == day))
            return;

        _context.AddItem(new DbEntity.ShiftView { ClinicianId = clinicianId, ShiftId = shiftId, ViewedOn = day, ViewedTimestamp = now });
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two requests in the same moment: the other one recorded it.
            _context.ChangeTracker.Clear();
        }
    }

    /// <summary>Staff and facility views: who is booked and how many requests are waiting. Two queries for the whole page (no per-row lookups).</summary>
    private async Task FillBookingAndRequests(List<ShiftModel> models)
    {
        var (booked, pending) = await LoadBookingAndRequests(models.Select(x => x.ShiftId).ToList());
        foreach (var model in models)
            ApplyBookingAndRequests(model, booked, pending);
    }

    private sealed record BookedSummary(Guid BookingId, Guid ClinicianId, string FirstName, string LastName, bool NeedsOrientation);

    private async Task<(Dictionary<Guid, BookedSummary> Booked, Dictionary<Guid, int> Pending)> LoadBookingAndRequests(List<Guid> ids)
    {
        var bookings = await _context.Booking.AsNoTracking().Active()
            .Where(x => ids.Contains(x.ShiftId))
            .Select(x => new { x.ShiftId, BookingId = x.Id, x.ClinicianId, x.Clinician.FirstName, x.Clinician.LastName, x.Status, x.Shift.FacilityId })
            .ToListAsync();
        var completed = await Orientation.Completed(_context, bookings.Select(x => (x.ClinicianId, x.FacilityId)).Distinct().ToList());
        var pending = (await _context.ShiftRequest.AsNoTracking()
                .Where(x => ids.Contains(x.ShiftId) && x.Status == ShiftRequestStatusConstants.Pending)
                .Select(x => x.ShiftId).ToListAsync())
            .GroupBy(x => x).ToDictionary(x => x.Key, x => x.Count());

        var booked = bookings.GroupBy(x => x.ShiftId)
            .ToDictionary(x => x.Key, x => { var b = x.First(); return new BookedSummary(b.BookingId, b.ClinicianId, b.FirstName, b.LastName, Orientation.Needs(b.Status, b.ClinicianId, b.FacilityId, completed)); });
        return (booked, pending);
    }

    private static void ApplyBookingAndRequests(ShiftModel model, Dictionary<Guid, BookedSummary> booked, Dictionary<Guid, int> pending)
    {
        booked.TryGetValue(model.ShiftId, out var booking);
        model.BookingId = booking?.BookingId;
        model.BookedClinicianId = booking?.ClinicianId;
        model.BookedClinicianName = booking is null ? null : $"{booking.FirstName} {booking.LastName}";
        model.NeedsOrientation = booking?.NeedsOrientation;
        model.PendingRequestCount = pending.TryGetValue(model.ShiftId, out var count) ? count : 0;
    }
}
