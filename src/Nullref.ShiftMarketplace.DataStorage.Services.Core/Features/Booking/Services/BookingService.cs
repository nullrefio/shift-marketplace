using System.Data.Common;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Reliability.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Services;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;

public interface IBookingService
{
    [CommandMethod]
    Task<BookingModel> Claim(Guid shiftId);
    [CommandMethod]
    Task<ShiftRequestModel> Request(Guid shiftId, RequestShiftModel model);
    [CommandMethod("Withdraw")]
    Task WithdrawRequest(Guid shiftId);
    [QueryMethod]
    Task<List<ShiftRequestModel>> ListRequests(Guid shiftId);
    [CommandMethod]
    Task<BookingModel> Accept(Guid shiftId, Guid requestId);
    [CommandMethod]
    Task Decline(Guid shiftId, Guid requestId);
    [QueryMethod("ListMine")]
    Task<PaginatedResponseModel<BookingModel, BookingFilterModel>> ListOwn(BookingFilterModel paging);
    [CommandMethod("CancelOwn")]
    Task<BookingModel> CancelByClinician(Guid bookingId, CancelBookingModel model);
    [CommandMethod]
    Task<BookingModel> CheckIn(Guid bookingId, SaveCheckPointModel model);
    [CommandMethod]
    Task<BookingModel> CheckOut(Guid bookingId, SaveCheckPointModel model);

    // Internal (no CQRS attribute): reached through ShiftService.Cancel, which owns the permission check.
    Task CancelByFacility(Guid shiftId, CancellationReasonConstants reason);
}

/// <summary>
/// Claiming, requesting, cancelling and working shifts.
/// <b>The double-booking guard (D6):</b> a booking is made in one transaction that (1) takes a per-clinician advisory lock, so two
/// simultaneous claims by one clinician for overlapping shifts are serialised, (2) re-reads the shift and re-runs eligibility, then (3)
/// inserts the booking and marks the shift Filled. The filtered unique index on <c>booking.shift_id</c> (active statuses) is the last word:
/// when two clinicians claim the same shift, one commits and the other gets "just taken" (a 409). Only PostgreSQL proves this; the
/// in-memory provider enforces neither the lock nor the index.
/// </summary>
[ScopedLifetime]
public class BookingService : ServiceBase, IBookingService
{
    /// <summary>A clinician can check in from this long before the start.</summary>
    public const int CheckInOpensMinutesBeforeStart = 60;

    private readonly IEligibilityService _eligibility;
    private readonly INotificationService _notifications;
    private readonly IReliabilityService _reliability;
    private readonly ITimesheetPushService _timesheetPush;
    private readonly IShiftOfferService _offers;
    private readonly ISwapCloser _swaps;

    public BookingService(
        IServiceConfiguration serviceConfiguration,
        IEligibilityService eligibility,
        INotificationService notifications,
        IReliabilityService reliability,
        ITimesheetPushService timesheetPush,
        IShiftOfferService offers,
        ISwapCloser swaps)
        : base(serviceConfiguration)
    {
        _eligibility = eligibility.ThrowIfArgumentNull();
        _notifications = notifications.ThrowIfArgumentNull();
        _reliability = reliability.ThrowIfArgumentNull();
        _timesheetPush = timesheetPush.ThrowIfArgumentNull();
        _offers = offers.ThrowIfArgumentNull();
        _swaps = swaps.ThrowIfArgumentNull();
    }

    public async Task<BookingModel> Claim(Guid shiftId)
    {
        var caller = await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();

        var preview = await _context.Shift.AsNoTracking().FirstOrDefaultAsync(x => x.Id == shiftId).ThrowIfNotFoundAsync(nameof(_context.Shift));
        if (preview.ClaimMode != ClaimModeConstants.InstantBook)
            throw new RequestValidationException(nameof(shiftId), "This facility reviews requests; ask for the shift instead of claiming it.");

        var booking = await Book(shiftId, clinicianId, null);
        await NotifyBooked(booking.Id, NotificationKindConstants.ClaimConfirmed);
        return await ModelOf(booking.Id, caller);
    }

    public async Task<ShiftRequestModel> Request(Guid shiftId, RequestShiftModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();

        var shift = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstOrDefaultAsync(x => x.Id == shiftId).ThrowIfNotFoundAsync(nameof(_context.Shift));
        if (shift.ClaimMode != ClaimModeConstants.Request)
            throw new RequestValidationException(nameof(shiftId), "This shift is instant-book; claim it instead of requesting it.");
        if (shift.Status != ShiftStatusConstants.Open || shift.StartTimestamp <= _dateService.CurrentDate)
            throw new EntityExistsException(nameof(_context.Shift));

        var eligibility = (await _eligibility.EvaluateMany(shift, [clinicianId]))[clinicianId];
        if (!eligibility.IsEligible)
            throw new RequestValidationException(nameof(shiftId), string.Join(" ", eligibility.Unmet.Select(x => x.Message)));

        var request = await _context.ShiftRequest.FirstOrDefaultAsync(x => x.ShiftId == shiftId && x.ClinicianId == clinicianId);
        if (request is not null && request.Status != ShiftRequestStatusConstants.Withdrawn)
            throw new EntityExistsException(nameof(_context.ShiftRequest));

        if (request is null)
        {
            request = new DbEntity.ShiftRequest { ShiftId = shiftId, ClinicianId = clinicianId };
            _context.AddItem(request);
        }

        request.Status = ShiftRequestStatusConstants.Pending;
        request.Note = model.Note;
        request.RequestedTimestamp = _dateService.CurrentDate;
        request.DecidedTimestamp = null;
        await _context.SaveChangesAsync();

        var clinician = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == clinicianId);
        await NotifyFacility(shift, NotificationKindConstants.RequestReceived, $"{clinician.FirstName} {clinician.LastName} asked for a shift",
            $"{clinician.FirstName} {clinician.LastName} asked for the {NotificationTemplates.Discipline(shift.Discipline)} shift on {NotificationTemplates.When(shift)}.");

        return (await RankRequests(shift, [request]))[0];
    }

    public async Task WithdrawRequest(Guid shiftId)
    {
        await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();

        var request = await _context.ShiftRequest
            .FirstOrDefaultAsync(x => x.ShiftId == shiftId && x.ClinicianId == clinicianId && x.Status == ShiftRequestStatusConstants.Pending)
            .ThrowIfNotFoundAsync(nameof(_context.ShiftRequest));
        request.Status = ShiftRequestStatusConstants.Withdrawn;
        request.DecidedTimestamp = _dateService.CurrentDate;
        await _context.SaveChangesAsync();
    }

    public async Task<List<ShiftRequestModel>> ListRequests(Guid shiftId)
    {
        await RequirePermission(PermissionConstants.RequestReview);
        await GetVisibleShift(shiftId);

        var shift = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == shiftId);
        var requests = await _context.ShiftRequest.AsNoTracking()
            .Where(x => x.ShiftId == shiftId && x.Status != ShiftRequestStatusConstants.Withdrawn)
            .ToListAsync();
        return await RankRequests(shift, requests);
    }

    public async Task<BookingModel> Accept(Guid shiftId, Guid requestId)
    {
        var caller = await RequirePermission(PermissionConstants.RequestReview);
        await GetVisibleShift(shiftId);

        var request = await _context.ShiftRequest.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == requestId && x.ShiftId == shiftId)
            .ThrowIfNotFoundAsync(nameof(_context.ShiftRequest));
        if (request.Status != ShiftRequestStatusConstants.Pending)
            throw new EntityExistsException(nameof(_context.ShiftRequest));

        var booking = await Book(shiftId, request.ClinicianId, requestId);
        await NotifyBooked(booking.Id, NotificationKindConstants.RequestAccepted);

        var declined = await _context.ShiftRequest.AsNoTracking()
            .Where(x => x.ShiftId == shiftId && x.Status == ShiftRequestStatusConstants.Declined && x.DecidedTimestamp >= booking.BookedTimestamp)
            .Select(x => x.ClinicianId).ToListAsync();
        var shift = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == shiftId);
        foreach (var clinician in await _context.Clinician.AsNoTracking().Where(x => declined.Contains(x.Id)).ToListAsync())
            await _notifications.Send(NotificationTemplates.ToClinician(NotificationKindConstants.RequestDeclined, clinician, shift,
                "The shift was filled", $"The {NotificationTemplates.Discipline(shift.Discipline)} shift at {shift.Facility.Name} on {NotificationTemplates.When(shift)} went to someone else."));

        return await ModelOf(booking.Id, caller);
    }

    public async Task Decline(Guid shiftId, Guid requestId)
    {
        await RequirePermission(PermissionConstants.RequestReview);
        await GetVisibleShift(shiftId);

        var request = await _context.ShiftRequest
            .FirstOrDefaultAsync(x => x.Id == requestId && x.ShiftId == shiftId && x.Status == ShiftRequestStatusConstants.Pending)
            .ThrowIfNotFoundAsync(nameof(_context.ShiftRequest));
        request.Status = ShiftRequestStatusConstants.Declined;
        request.DecidedTimestamp = _dateService.CurrentDate;
        await _context.SaveChangesAsync();

        var shift = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == shiftId);
        var clinician = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == request.ClinicianId);
        await _notifications.Send(NotificationTemplates.ToClinician(NotificationKindConstants.RequestDeclined, clinician, shift,
            "Your request was declined", $"The {NotificationTemplates.Discipline(shift.Discipline)} shift at {shift.Facility.Name} on {NotificationTemplates.When(shift)}."));
    }

    public async Task<PaginatedResponseModel<BookingModel, BookingFilterModel>> ListOwn(BookingFilterModel paging)
    {
        paging.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();

        var page = await BookingQuery().Where(x => x.ClinicianId == clinicianId)
            .Mapper(paging, x => x.ToModel(caller))
            .ApplySort()
            .ToPagedModel(_context);
        await ApplyOrientation(page.Items, await Orientation.Completed(_context, page.Items.Select(x => (x.ClinicianId, x.FacilityId)).Distinct().ToList()));
        return page;
    }

    public async Task<BookingModel> CancelByClinician(Guid bookingId, CancelBookingModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();

        var booking = await _context.Booking
            .Include(x => x.Shift).ThenInclude(x => x.Facility)
            .FirstOrDefaultAsync(x => x.Id == bookingId && x.ClinicianId == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.Booking));
        if (booking.Status != BookingStatusConstants.Confirmed)
            throw new EntityInUseException(nameof(_context.Booking));

        var shift = booking.Shift;
        var now = _dateService.CurrentDate;
        var late = (shift.StartTimestamp - now).TotalHours <= shift.Facility.ClinicianCancelWindowHours;

        booking.Status = BookingStatusConstants.CancelledByClinician;
        booking.CancelledTimestamp = now;
        booking.CancellationReason = model.Reason;
        if (late)
            _context.AddItem(new DbEntity.ReliabilityEvent { ClinicianId = clinicianId, BookingId = booking.Id, Kind = ReliabilityEventConstants.LateCancel, OccurredTimestamp = now });

        // The shift re-opens (and is offered again) unless it has already started.
        var reopened = shift.StartTimestamp > now;
        shift.Status = reopened ? ShiftStatusConstants.Open : ShiftStatusConstants.Unfilled;
        await _context.SaveChangesAsync();

        if (late)
            await _reliability.Recalculate(clinicianId);

        await _swaps.CloseOpenSwaps(bookingId);
        var loaded = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == shift.Id);
        await NotifyFacility(loaded, NotificationKindConstants.ShiftCancelled, "A clinician cancelled",
            $"The clinician cancelled the {NotificationTemplates.Discipline(loaded.Discipline)} shift on {NotificationTemplates.When(loaded)}." + (reopened ? " It is open again." : string.Empty));
        if (reopened)
            await _offers.NotifyEligibleClinicians(shift.Id, clinicianId);

        return await ModelOf(bookingId, caller);
    }

    public async Task CancelByFacility(Guid shiftId, CancellationReasonConstants reason)
    {
        var booking = await _context.Booking
            .Include(x => x.Shift).ThenInclude(x => x.Facility)
            .Include(x => x.Clinician)
            .Where(x => x.ShiftId == shiftId && x.Status == BookingStatusConstants.Confirmed)
            .FirstOrDefaultAsync()
            .ThrowIfNotFoundAsync(nameof(_context.Booking));

        var shift = booking.Shift;
        var facility = shift.Facility;
        var now = _dateService.CurrentDate;

        // Inside the facility's own window the configured fee line is owed (decision D9): stored data, not a code branch.
        if ((shift.StartTimestamp - now).TotalHours <= facility.FacilityCancelWindowHours && facility.FacilityCancelFeeAmount > 0)
        {
            booking.CancellationFeeAmount = facility.FacilityCancelFeeAmount;
            if (booking.WorkerSource == WorkerSourceConstants.Agency)
                _timesheetPush.Enqueue(booking.Id);
        }

        booking.Status = BookingStatusConstants.CancelledByFacility;
        booking.CancelledTimestamp = now;
        booking.CancellationReason = reason;
        shift.Status = ShiftStatusConstants.Cancelled;
        shift.CancelledTimestamp = now;
        shift.CancellationReason = reason;
        await _context.SaveChangesAsync();

        await _swaps.CloseOpenSwaps(booking.Id);
        var loaded = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == shiftId);
        await _notifications.Send(NotificationTemplates.ToClinician(NotificationKindConstants.ShiftCancelled, booking.Clinician, loaded,
            "Your shift was cancelled", $"{facility.Name} cancelled the {NotificationTemplates.Discipline(loaded.Discipline)} shift on {NotificationTemplates.When(loaded)}."));
    }

    public async Task<BookingModel> CheckIn(Guid bookingId, SaveCheckPointModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();

        var booking = await _context.Booking
            .Include(x => x.Shift).ThenInclude(x => x.Facility)
            .FirstOrDefaultAsync(x => x.Id == bookingId && x.ClinicianId == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.Booking));
        if (booking.Status != BookingStatusConstants.Confirmed)
            throw new EntityInUseException(nameof(_context.Booking));

        var shift = booking.Shift;
        var now = _dateService.CurrentDate;
        if (now < shift.StartTimestamp.AddMinutes(-CheckInOpensMinutesBeforeStart) || now >= shift.EndTimestamp)
            throw new RequestValidationException(nameof(bookingId), $"You can check in from {CheckInOpensMinutesBeforeStart} minutes before the shift starts until it ends.");

        var distance = Geofence.DistanceMeters(model.Latitude, model.Longitude, shift.Facility.Latitude, shift.Facility.Longitude);
        var outside = Geofence.IsOutside(distance, shift.Facility.GeofenceRadiusMeters);
        if (outside && !model.AcceptOutside)
            throw new RequestValidationException(nameof(model.AcceptOutside), $"You're {Geofence.Describe(distance!.Value)} from {shift.Facility.Name}. Check in anyway?");

        booking.Status = BookingStatusConstants.CheckedIn;
        booking.CheckInTimestamp = now;
        booking.CheckInLatitude = model.Latitude;
        booking.CheckInLongitude = model.Longitude;
        booking.CheckInDistanceMeters = distance;
        booking.OutsideGeofence |= outside;
        shift.Status = ShiftStatusConstants.InProgress;

        var late = now > shift.StartTimestamp.AddMinutes(shift.Facility.LateCheckInGraceMinutes);
        if (late)
            _context.AddItem(new DbEntity.ReliabilityEvent { ClinicianId = clinicianId, BookingId = booking.Id, Kind = ReliabilityEventConstants.LateCheckIn, OccurredTimestamp = now });
        await _context.SaveChangesAsync();

        await _swaps.CloseOpenSwaps(bookingId);
        if (late)
            await _reliability.Recalculate(clinicianId);

        return await ModelOf(bookingId, caller);
    }

    public async Task<BookingModel> CheckOut(Guid bookingId, SaveCheckPointModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();

        var booking = await _context.Booking
            .Include(x => x.Shift).ThenInclude(x => x.Facility)
            .FirstOrDefaultAsync(x => x.Id == bookingId && x.ClinicianId == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.Booking));
        if (booking.Status != BookingStatusConstants.CheckedIn)
            throw new EntityInUseException(nameof(_context.Booking));

        var facility = booking.Shift.Facility;
        var distance = Geofence.DistanceMeters(model.Latitude, model.Longitude, facility.Latitude, facility.Longitude);
        var outside = Geofence.IsOutside(distance, facility.GeofenceRadiusMeters);
        if (outside && !model.AcceptOutside)
            throw new RequestValidationException(nameof(model.AcceptOutside), $"You're {Geofence.Describe(distance!.Value)} from {facility.Name}. Check out anyway?");

        booking.Status = BookingStatusConstants.Completed;
        booking.CheckOutTimestamp = _dateService.CurrentDate;
        booking.CheckOutLatitude = model.Latitude;
        booking.CheckOutLongitude = model.Longitude;
        booking.CheckOutDistanceMeters = distance;
        booking.OutsideGeofence |= outside;
        booking.Shift.Status = ShiftStatusConstants.Completed;

        // The hours now wait for the facility to confirm them; the hand-off to Timesheets happens at sign-off (step 39).
        await _context.SaveChangesAsync();
        await NotifySignOffNeeded(booking);

        return await ModelOf(bookingId, caller);
    }

    /// <summary>
    /// Books the clinician in one transaction (see the class remarks). <see cref="EntityExistsException"/> (409) means "just taken";
    /// <see cref="RequestValidationException"/> (422) carries the unmet requirements.
    /// </summary>
    private async Task<DbEntity.Booking> Book(Guid shiftId, Guid clinicianId, Guid? requestId)
    {
        var relational = _context.Database.IsRelational();
        var transaction = relational ? await _context.Database.BeginTransactionAsync() : null;
        try
        {
            if (relational)
                await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({clinicianId.ToString()}, 0))");

            var shift = await _context.Shift.WithFacilityAndUnit().FirstOrDefaultAsync(x => x.Id == shiftId).ThrowIfNotFoundAsync(nameof(_context.Shift));
            if (shift.Status != ShiftStatusConstants.Open || shift.StartTimestamp <= _dateService.CurrentDate)
                throw new EntityExistsException(nameof(_context.Shift));

            var eligibility = (await _eligibility.EvaluateMany(shift, [clinicianId]))[clinicianId];
            if (!eligibility.IsEligible)
                throw new RequestValidationException(nameof(shiftId), string.Join(" ", eligibility.Unmet.Select(x => x.Message)));

            var now = _dateService.CurrentDate;

            // A member of the facility's own float pool is the facility's worker (decision P7): no agency rates, no timesheet hand-off.
            var today = DateOnly.FromDateTime(now);
            var inPool = await _context.FloatPoolMember.AnyAsync(x => x.FacilityId == shift.FacilityId && x.ClinicianId == clinicianId
                && x.ActiveFrom <= today && (x.ActiveTo == null || x.ActiveTo >= today));
            var booking = new DbEntity.Booking
            {
                ShiftId = shiftId, ClinicianId = clinicianId, Status = BookingStatusConstants.Confirmed, BookedTimestamp = now, SourceRequestId = requestId,
                EligibilitySnapshotJson = EligibilitySnapshot.ToJson(eligibility, now),
                WorkerSource = inPool ? WorkerSourceConstants.FacilityFloatPool : WorkerSourceConstants.Agency,
            };
            _context.AddItem(booking);
            shift.Status = ShiftStatusConstants.Filled;
            shift.FilledTimestamp ??= now; // the first booking only: time to fill is not restarted by a cancel and rebook

            if (requestId is not null)
            {
                foreach (var request in await _context.ShiftRequest.Where(x => x.ShiftId == shiftId && x.Status == ShiftRequestStatusConstants.Pending).ToListAsync())
                {
                    request.Status = request.Id == requestId ? ShiftRequestStatusConstants.Accepted : ShiftRequestStatusConstants.Declined;
                    request.DecidedTimestamp = now;
                }
            }

            await _context.SaveChangesAsync();
            if (transaction is not null)
                await transaction.CommitAsync();
            return booking;
        }
        catch (DbUpdateException) when (relational)
        {
            await transaction!.RollbackAsync();
            _context.ChangeTracker.Clear();

            // The filtered unique index fired: someone else's booking won the shift.
            await _context.Booking.AsNoTracking().Active().AnyAsync(x => x.ShiftId == shiftId).ThrowIfExistsAsync(nameof(_context.Shift));
            throw;
        }
        catch
        {
            if (transaction is not null)
                await transaction.RollbackAsync();
            throw;
        }
        finally
        {
            if (transaction is not null)
                await transaction.DisposeAsync();
        }
    }

    private async Task NotifyBooked(Guid bookingId, NotificationKindConstants kind)
    {
        var booking = await _context.Booking.AsNoTracking().Include(x => x.Clinician).FirstAsync(x => x.Id == bookingId);
        var shift = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == booking.ShiftId);
        var when = NotificationTemplates.When(shift);
        var oriented = await Orientation.Completed(_context, [(booking.ClinicianId, shift.FacilityId)]);
        var arrival = ArrivalDetails.Describe(shift.FacilityUnit, shift.Facility, Orientation.Needs(BookingStatusConstants.Confirmed, booking.ClinicianId, shift.FacilityId, oriented));

        await _notifications.Send(NotificationTemplates.ToClinician(kind, booking.Clinician, shift,
            "You're booked", $"{shift.Facility.Name}, {shift.FacilityUnit.Name}: {when}.{arrival}"));
        await NotifyFacility(shift, kind, "A clinician is booked",
            $"{booking.Clinician.FirstName} {booking.Clinician.LastName} is booked for the {NotificationTemplates.Discipline(shift.Discipline)} shift on {when}.");
    }

    private async Task NotifyFacility(DbEntity.Shift shift, NotificationKindConstants kind, string subject, string body)
    {
        var recipients = await _context.FacilityUser.AsNoTracking()
            .Where(x => x.FacilityId == shift.FacilityId && x.AppUser.IsActive)
            .Select(x => new { x.AppUserId, x.AppUser.DisplayName, x.AppUser.Email })
            .ToListAsync();

        foreach (var recipient in recipients)
            await _notifications.Send(new NotificationRequest(kind, null, recipient.AppUserId, shift.Id, recipient.DisplayName, recipient.Email, subject, body, NotificationTemplates.Fields(shift)));
    }

    /// <summary>Ranks pending requests: favourites, then reliability, then years in the unit, then who asked first.</summary>
    private async Task<List<ShiftRequestModel>> RankRequests(DbEntity.Shift shift, List<DbEntity.ShiftRequest> requests)
    {
        var ids = requests.Select(x => x.ClinicianId).Distinct().ToList();
        var clinicians = await _context.Clinician.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var favorites = (await _context.FacilityFavorite.AsNoTracking().Where(x => x.FacilityId == shift.FacilityId && ids.Contains(x.ClinicianId)).Select(x => x.ClinicianId).ToListAsync()).ToHashSet();
        var years = await _context.ClinicianUnitExperience.AsNoTracking().Where(x => x.UnitType == shift.FacilityUnit.UnitType && ids.Contains(x.ClinicianId)).ToDictionaryAsync(x => x.ClinicianId, x => x.Years);
        var eligibility = await _eligibility.EvaluateMany(shift, ids);
        var zone = DateTimeZoneProviders.Tzdb[shift.TimeZoneId];

        var pending = requests.Where(x => x.Status == ShiftRequestStatusConstants.Pending)
            .OrderByDescending(x => favorites.Contains(x.ClinicianId))
            .ThenByDescending(x => clinicians[x.ClinicianId].ReliabilityScore)
            .ThenByDescending(x => years.TryGetValue(x.ClinicianId, out var y) ? y : 0)
            .ThenBy(x => x.RequestedTimestamp)
            .ToList();
        var rest = requests.Where(x => x.Status != ShiftRequestStatusConstants.Pending).OrderBy(x => x.RequestedTimestamp).ToList();

        return pending.Concat(rest).Select(x => new ShiftRequestModel
        {
            RequestId = x.Id,
            ShiftId = x.ShiftId,
            ClinicianId = x.ClinicianId,
            ClinicianName = $"{clinicians[x.ClinicianId].FirstName} {clinicians[x.ClinicianId].LastName}",
            Status = x.Status,
            Note = x.Note,
            Requested = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(x.RequestedTimestamp), zone),
            IsFavorite = favorites.Contains(x.ClinicianId),
            ReliabilityScore = clinicians[x.ClinicianId].ReliabilityScore,
            YearsInUnit = years.TryGetValue(x.ClinicianId, out var y) ? y : null,
            DistanceMiles = eligibility[x.ClinicianId].DistanceMiles,
            StillEligible = eligibility[x.ClinicianId].IsEligible,
            Rank = x.Status == ShiftRequestStatusConstants.Pending ? pending.IndexOf(x) + 1 : 0,
        }).ToList();
    }

    /// <summary>Tells the facility's users that a worked shift is waiting for its hours to be confirmed.</summary>
    private async Task NotifySignOffNeeded(DbEntity.Booking booking)
    {
        var shift = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == booking.ShiftId);
        var clinician = await _context.Clinician.AsNoTracking().Where(x => x.Id == booking.ClinicianId).Select(x => x.FirstName + " " + x.LastName).FirstAsync();
        var recipients = await _context.FacilityUser.AsNoTracking()
            .Where(x => x.FacilityId == shift.FacilityId && x.AppUser.IsActive)
            .Select(x => new { x.AppUserId, x.AppUser.DisplayName, x.AppUser.Email })
            .ToListAsync();
        foreach (var r in recipients)
            await _notifications.Send(new NotificationRequest(NotificationKindConstants.SignOffNeeded, null, r.AppUserId, shift.Id, r.DisplayName, r.Email,
                "Hours to sign off", $"{clinician} finished the shift on {NotificationTemplates.When(shift)}. Please confirm the hours; if nobody does, they are confirmed automatically after {SignOffRules.AutoSignAfterHours} hours.",
                NotificationTemplates.Fields(shift)));
    }

    private IQueryable<DbEntity.Booking> BookingQuery()
        => _context.Booking.AsNoTracking()
            .Include(x => x.Clinician)
            .Include(x => x.Shift).ThenInclude(x => x.Facility)
            .Include(x => x.Shift).ThenInclude(x => x.FacilityUnit);

    private async Task<BookingModel> ModelOf(Guid bookingId, DbEntity.AppUser caller)
    {
        var model = (await BookingQuery().FirstAsync(x => x.Id == bookingId)).ToModel(caller);
        await ApplyOrientation([model], await Orientation.Completed(_context, [(model.ClinicianId, model.FacilityId)]));
        return model;
    }

    /// <summary>Sets the orientation flag and note on bookings that are still to be worked, given who has already completed a shift where.</summary>
    private Task ApplyOrientation(IEnumerable<BookingModel> models, HashSet<(Guid ClinicianId, Guid FacilityId)> completed)
    {
        foreach (var model in models)
        {
            model.NeedsOrientation = Orientation.Needs(model.Status, model.ClinicianId, model.FacilityId, completed);
            if (!model.NeedsOrientation)
                model.OrientationNote = null;
        }
        return Task.CompletedTask;
    }
}
