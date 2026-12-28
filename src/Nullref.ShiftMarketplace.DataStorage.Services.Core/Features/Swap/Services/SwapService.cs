using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Utilities;
using Microsoft.EntityFrameworkCore;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Services;

public interface ISwapService
{
    /// <summary>What colleagues offer the caller, and the caller's own swaps.</summary>
    [QueryMethod]
    Task<SwapBoardModel> Get();
    /// <summary>Swaps waiting for the caller's facility (or any facility, for agency staff) to approve.</summary>
    [QueryMethod("Approvals")]
    Task<List<SwapModel>> ListApprovals();
    [CommandMethod("Offer")]
    Task<SwapModel> Open(Guid bookingId, OpenSwapModel model);
    [CommandMethod]
    Task<SwapModel> Take(Guid swapId);
    [CommandMethod]
    Task<SwapModel> Withdraw(Guid swapId);
    [CommandMethod]
    Task<SwapModel> Approve(Guid swapId);
    [CommandMethod]
    Task<SwapModel> Decline(Guid swapId);
}

/// <summary>
/// Shift swaps. A booked clinician offers the shift; eligible colleagues are told; the first to take it either gets it at once
/// or, when the facility wants to approve swaps, waits for a facility user. The one-active-booking-per-shift guard (D6) is what keeps this safe: the
/// original booking becomes <see cref="BookingStatusConstants.SwappedOut"/> (not an active state) and the taker's booking is inserted after it, in one
/// transaction under the taker's advisory lock. Eligibility runs on the taker, as it does for any booking. The clinician who gave the shift away is
/// not penalised.
/// </summary>
[ScopedLifetime]
public class SwapService : ServiceBase, ISwapService
{
    /// <summary>The most colleagues told about one swap, nearest first. The swap board shows it to everyone eligible either way.</summary>
    private const int NotifyLimit = 25;

    private readonly IEligibilityService _eligibility;
    private readonly INotificationService _notifications;

    public SwapService(IServiceConfiguration serviceConfiguration, IEligibilityService eligibility, INotificationService notifications)
        : base(serviceConfiguration)
    {
        _eligibility = eligibility.ThrowIfArgumentNull();
        _notifications = notifications.ThrowIfArgumentNull();
    }

    public async Task<SwapBoardModel> Get()
    {
        var caller = await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();
        var clinician = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == clinicianId);
        var now = _dateService.CurrentDate;

        var open = await Query().Where(x => x.Status == SwapStatusConstants.Open && x.OfferedByClinicianId != clinicianId && x.Shift.StartTimestamp > now
            && x.Shift.Discipline == clinician.Discipline && x.Shift.Facility.IsActive).ToListAsync();
        var favorites = (await _context.ClinicianFavoriteFacility.AsNoTracking().Where(x => x.ClinicianId == clinicianId).Select(x => x.FacilityId).ToListAsync()).ToHashSet();

        var available = new List<SwapModel>();
        foreach (var swap in open)
        {
            var result = (await _eligibility.EvaluateMany(swap.Shift, [clinicianId]))[clinicianId];
            if (!result.IsEligible)
                continue;
            available.Add(swap.ToModel(caller, clinicianId, favorites, now, result.DistanceMiles));
        }

        var mine = await Query().Where(x => (x.OfferedByClinicianId == clinicianId || x.TakerClinicianId == clinicianId) && x.OfferedTimestamp > now.AddDays(-30))
            .OrderByDescending(x => x.OfferedTimestamp).Take(50).ToListAsync();

        return new SwapBoardModel
        {
            Available = available.OrderByDescending(x => x.IsFavoriteFacility).ThenBy(x => x.Start).ToList(),
            Mine = mine.Select(x => x.ToModel(caller, clinicianId, favorites, now, null)).ToList(),
        };
    }

    public async Task<List<SwapModel>> ListApprovals()
    {
        var caller = await RequirePermission(PermissionConstants.RequestReview);
        var visible = await VisibleShifts();
        var now = _dateService.CurrentDate;
        var swaps = await Query().Where(x => x.Status == SwapStatusConstants.PendingApproval && x.Shift.StartTimestamp > now && visible.Any(s => s.Id == x.ShiftId))
            .OrderBy(x => x.Shift.StartTimestamp).ToListAsync();
        return swaps.Select(x => x.ToModel(caller, null, [], now, null)).ToList();
    }

    public async Task<SwapModel> Open(Guid bookingId, OpenSwapModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();
        var now = _dateService.CurrentDate;

        var booking = await _context.Booking.AsNoTracking().Include(x => x.Shift)
            .FirstOrDefaultAsync(x => x.Id == bookingId && x.ClinicianId == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Booking));
        if (booking.Status != BookingStatusConstants.Confirmed)
            throw new RequestValidationException(nameof(bookingId), "Only a shift you are booked on and have not started can be offered to someone else.");
        if (booking.Shift.StartTimestamp <= now)
            throw new RequestValidationException(nameof(bookingId), "That shift has already started.");
        await _context.ShiftSwap.AnyAsync(x => x.BookingId == bookingId && (x.Status == SwapStatusConstants.Open || x.Status == SwapStatusConstants.PendingApproval)).ThrowIfExistsAsync(nameof(_context.ShiftSwap));

        var swap = new DbEntity.ShiftSwap
        {
            BookingId = bookingId, ShiftId = booking.ShiftId, OfferedByClinicianId = clinicianId, Status = SwapStatusConstants.Open, Note = model.Note, OfferedTimestamp = now,
        };
        _context.AddItem(swap);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new EntityExistsException(nameof(_context.ShiftSwap));
        }

        await NotifyColleagues(swap.Id);
        return await ModelOf(swap.Id, caller, clinicianId);
    }

    public async Task<SwapModel> Take(Guid swapId)
    {
        var caller = await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();

        var preview = await _context.ShiftSwap.AsNoTracking().Include(x => x.Shift).ThenInclude(x => x.Facility)
            .FirstOrDefaultAsync(x => x.Id == swapId).ThrowIfNotFoundAsync(nameof(_context.ShiftSwap));
        if (preview.OfferedByClinicianId == clinicianId)
            throw new RequestValidationException(nameof(swapId), "That is your own shift.");

        var needsApproval = preview.Shift.Facility.SwapNeedsApproval;
        await Transact(clinicianId, async () =>
        {
            var swap = await _context.ShiftSwap.Include(x => x.Shift).ThenInclude(x => x.Facility).Include(x => x.Shift).ThenInclude(x => x.FacilityUnit).FirstAsync(x => x.Id == swapId);
            if (swap.Status != SwapStatusConstants.Open || swap.Shift.StartTimestamp <= _dateService.CurrentDate)
                throw new EntityExistsException(nameof(_context.ShiftSwap));
            await RequireEligible(swap.Shift, clinicianId);

            var now = _dateService.CurrentDate;
            swap.TakerClinicianId = clinicianId;
            swap.TakenTimestamp = now;
            if (needsApproval)
            {
                swap.Status = SwapStatusConstants.PendingApproval;
                await _context.SaveChangesAsync();
            }
            else
                await Complete(swap, now);
        });

        if (needsApproval)
            await NotifyFacilityToApprove(swapId);
        else
            await NotifyDecided(swapId, approved: true);
        return await ModelOf(swapId, caller, clinicianId);
    }

    public async Task<SwapModel> Withdraw(Guid swapId)
    {
        var caller = await RequirePermission(PermissionConstants.ShiftClaim);
        var clinicianId = await GetCallerClinicianId() ?? throw new ForbiddenException();

        var swap = await _context.ShiftSwap.FirstOrDefaultAsync(x => x.Id == swapId && x.OfferedByClinicianId == clinicianId).ThrowIfNotFoundAsync(nameof(_context.ShiftSwap));
        if (swap.Status is not (SwapStatusConstants.Open or SwapStatusConstants.PendingApproval))
            throw new EntityInUseException(nameof(_context.ShiftSwap));

        var taker = swap.TakerClinicianId;
        swap.Status = SwapStatusConstants.Cancelled;
        swap.DecidedTimestamp = _dateService.CurrentDate;
        await _context.SaveChangesAsync();

        if (taker is not null)
            await NotifyClinician(taker.Value, swap.ShiftId, "The swap was withdrawn", "The clinician took the shift back, so it stays with them.");
        return await ModelOf(swapId, caller, clinicianId);
    }

    public async Task<SwapModel> Approve(Guid swapId)
    {
        var caller = await RequirePermission(PermissionConstants.RequestReview);
        var preview = await _context.ShiftSwap.AsNoTracking().FirstOrDefaultAsync(x => x.Id == swapId).ThrowIfNotFoundAsync(nameof(_context.ShiftSwap));
        await GetVisibleShift(preview.ShiftId);
        if (preview.Status != SwapStatusConstants.PendingApproval || preview.TakerClinicianId is not { } taker)
            throw new EntityExistsException(nameof(_context.ShiftSwap));

        await Transact(taker, async () =>
        {
            var swap = await _context.ShiftSwap.Include(x => x.Shift).ThenInclude(x => x.Facility).Include(x => x.Shift).ThenInclude(x => x.FacilityUnit).FirstAsync(x => x.Id == swapId);
            if (swap.Status != SwapStatusConstants.PendingApproval || swap.Shift.StartTimestamp <= _dateService.CurrentDate)
                throw new EntityExistsException(nameof(_context.ShiftSwap));
            await RequireEligible(swap.Shift, taker);
            await Complete(swap, _dateService.CurrentDate);
        });

        await NotifyDecided(swapId, approved: true);
        return await ModelOf(swapId, caller, null);
    }

    public async Task<SwapModel> Decline(Guid swapId)
    {
        var caller = await RequirePermission(PermissionConstants.RequestReview);
        var swap = await _context.ShiftSwap.FirstOrDefaultAsync(x => x.Id == swapId).ThrowIfNotFoundAsync(nameof(_context.ShiftSwap));
        await GetVisibleShift(swap.ShiftId);
        if (swap.Status != SwapStatusConstants.PendingApproval || swap.TakerClinicianId is not { } taker)
            throw new EntityExistsException(nameof(_context.ShiftSwap));

        // The offer goes back on the board for someone else; the original booking was never touched.
        swap.Status = SwapStatusConstants.Open;
        swap.TakerClinicianId = null;
        swap.TakenTimestamp = null;
        await _context.SaveChangesAsync();

        await NotifyClinician(taker, swap.ShiftId, "The swap was not approved", "The facility did not approve taking over that shift.", NotificationKindConstants.SwapAccepted);
        await NotifyClinician(swap.OfferedByClinicianId, swap.ShiftId, "The swap was not approved", "The facility did not approve that swap. Your shift is still yours and the offer is open again.", NotificationKindConstants.SwapAccepted);
        return await ModelOf(swapId, caller, null);
    }

    /// <summary>Hands the shift over: the original booking steps aside first, then the taker's booking goes in, in the caller's transaction.</summary>
    private async Task Complete(DbEntity.ShiftSwap swap, DateTime now)
    {
        var shift = swap.Shift;
        var taker = swap.TakerClinicianId!.Value;
        var original = await _context.Booking.FirstAsync(x => x.Id == swap.BookingId);
        if (original.Status != BookingStatusConstants.Confirmed)
        {
            swap.Status = SwapStatusConstants.Cancelled;
            swap.DecidedTimestamp = now;
            await _context.SaveChangesAsync();
            throw new EntityExistsException(nameof(_context.ShiftSwap));
        }

        original.Status = BookingStatusConstants.SwappedOut;
        await _context.SaveChangesAsync();

        var eligibility = (await _eligibility.EvaluateMany(shift, [taker]))[taker];
        var today = DateOnly.FromDateTime(now);
        var inPool = await _context.FloatPoolMember.AnyAsync(x => x.FacilityId == shift.FacilityId && x.ClinicianId == taker
            && x.ActiveFrom <= today && (x.ActiveTo == null || x.ActiveTo >= today));
        var booking = new DbEntity.Booking
        {
            ShiftId = shift.Id, ClinicianId = taker, Status = BookingStatusConstants.Confirmed, BookedTimestamp = now,
            EligibilitySnapshotJson = EligibilitySnapshot.ToJson(eligibility, now),
            WorkerSource = inPool ? WorkerSourceConstants.FacilityFloatPool : WorkerSourceConstants.Agency,
        };
        _context.AddItem(booking);
        swap.Status = SwapStatusConstants.Completed;
        swap.DecidedTimestamp = now;
        swap.NewBookingId = booking.Id;
        await _context.SaveChangesAsync();
    }

    /// <summary>Runs the work under the taker's advisory lock in one transaction, so two takes or a take and a booking cannot both win the shift.</summary>
    private async Task Transact(Guid takerId, Func<Task> work)
    {
        var relational = _context.Database.IsRelational();
        var transaction = relational ? await _context.Database.BeginTransactionAsync() : null;
        try
        {
            if (relational)
                await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({takerId.ToString()}, 0))");
            await work();
            if (transaction is not null)
                await transaction.CommitAsync();
        }
        catch (DbUpdateException) when (relational)
        {
            await transaction!.RollbackAsync();
            _context.ChangeTracker.Clear();
            throw new EntityExistsException(nameof(_context.ShiftSwap));
        }
        catch
        {
            if (transaction is not null)
                await transaction.RollbackAsync();
            _context.ChangeTracker.Clear();
            throw;
        }
        finally
        {
            if (transaction is not null)
                await transaction.DisposeAsync();
        }
    }

    private async Task RequireEligible(DbEntity.Shift shift, Guid clinicianId)
    {
        var eligibility = (await _eligibility.EvaluateMany(shift, [clinicianId]))[clinicianId];
        if (!eligibility.IsEligible)
            throw new RequestValidationException(nameof(DbEntity.ShiftSwap.ShiftId), string.Join(" ", eligibility.Unmet.Select(x => x.Message)));
    }

    private async Task NotifyColleagues(Guid swapId)
    {
        try
        {
            var swap = await Query().FirstAsync(x => x.Id == swapId);
            var shift = swap.Shift;
            var candidates = await _context.Clinician.AsNoTracking().Where(x => x.IsActive && x.Discipline == shift.Discipline && x.Id != swap.OfferedByClinicianId).ToListAsync();
            var results = await _eligibility.EvaluateMany(shift, candidates.Select(x => x.Id).ToList());
            var facilityFavorites = (await _context.FacilityFavorite.AsNoTracking().Where(x => x.FacilityId == shift.FacilityId).Select(x => x.ClinicianId).ToListAsync()).ToHashSet();
            var likesFacility = (await _context.ClinicianFavoriteFacility.AsNoTracking().Where(x => x.FacilityId == shift.FacilityId).Select(x => x.ClinicianId).ToListAsync()).ToHashSet();

            var ordered = candidates.Where(x => results[x.Id].IsEligible)
                .OrderByDescending(x => facilityFavorites.Contains(x.Id)).ThenByDescending(x => likesFacility.Contains(x.Id))
                .ThenBy(x => results[x.Id].DistanceMiles ?? double.MaxValue).ThenBy(x => x.LastName).Take(NotifyLimit).ToList();

            foreach (var clinician in ordered)
                await _notifications.Send(NotificationTemplates.SwapOffer(clinician, shift, $"{swap.OfferedByClinician.FirstName} {swap.OfferedByClinician.LastName}"));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Telling colleagues about swap {SwapId} failed", swapId);
        }
    }

    private async Task NotifyFacilityToApprove(Guid swapId)
    {
        var swap = await Query().FirstAsync(x => x.Id == swapId);
        var taker = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == swap.TakerClinicianId);
        var recipients = await _context.FacilityUser.AsNoTracking().Where(x => x.FacilityId == swap.Shift.FacilityId && x.AppUser.IsActive)
            .Select(x => new { x.AppUserId, x.AppUser.DisplayName, x.AppUser.Email }).ToListAsync();
        foreach (var recipient in recipients)
            await _notifications.Send(new NotificationRequest(NotificationKindConstants.SwapRequested, null, recipient.AppUserId, swap.ShiftId, recipient.DisplayName, recipient.Email,
                "A shift swap needs your approval",
                $"{swap.OfferedByClinician.FirstName} {swap.OfferedByClinician.LastName} would like {taker.FirstName} {taker.LastName} to take the {NotificationTemplates.Discipline(swap.Shift.Discipline)} shift on {NotificationTemplates.When(swap.Shift)}.",
                NotificationTemplates.Fields(swap.Shift)));
        await NotifyClinician(swap.OfferedByClinicianId, swap.ShiftId, "Your swap is waiting for the facility", $"{taker.FirstName} {taker.LastName} took your shift. {swap.Shift.Facility.Name} has to approve it first; the shift is still yours until then.", NotificationKindConstants.SwapAccepted);
    }

    private async Task NotifyDecided(Guid swapId, bool approved)
    {
        var swap = await Query().FirstAsync(x => x.Id == swapId);
        var taker = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == swap.TakerClinicianId);
        var when = NotificationTemplates.When(swap.Shift);
        await NotifyClinician(swap.TakerClinicianId!.Value, swap.ShiftId, "The shift is yours", $"{swap.Shift.Facility.Name}, {swap.Shift.FacilityUnit.Name}: {when}.", NotificationKindConstants.SwapAccepted);
        await NotifyClinician(swap.OfferedByClinicianId, swap.ShiftId, "Your shift was taken over", $"{taker.FirstName} {taker.LastName} has your shift on {when}. You are off it.", NotificationKindConstants.SwapAccepted);
        var recipients = await _context.FacilityUser.AsNoTracking().Where(x => x.FacilityId == swap.Shift.FacilityId && x.AppUser.IsActive)
            .Select(x => new { x.AppUserId, x.AppUser.DisplayName, x.AppUser.Email }).ToListAsync();
        foreach (var recipient in recipients)
            await _notifications.Send(new NotificationRequest(NotificationKindConstants.SwapAccepted, null, recipient.AppUserId, swap.ShiftId, recipient.DisplayName, recipient.Email,
                "A shift changed hands", $"{taker.FirstName} {taker.LastName} took over the {NotificationTemplates.Discipline(swap.Shift.Discipline)} shift on {when} from {swap.OfferedByClinician.FirstName} {swap.OfferedByClinician.LastName}.",
                NotificationTemplates.Fields(swap.Shift)));
    }

    private async Task NotifyClinician(Guid clinicianId, Guid shiftId, string subject, string body, NotificationKindConstants kind = NotificationKindConstants.SwapAccepted)
    {
        var clinician = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == clinicianId);
        var shift = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == shiftId);
        await _notifications.Send(NotificationTemplates.ToClinician(kind, clinician, shift, subject, body));
    }

    private IQueryable<DbEntity.ShiftSwap> Query()
        => _context.ShiftSwap.AsNoTracking()
            .Include(x => x.OfferedByClinician).Include(x => x.TakerClinician)
            .Include(x => x.Shift).ThenInclude(x => x.Facility)
            .Include(x => x.Shift).ThenInclude(x => x.FacilityUnit);

    private async Task<SwapModel> ModelOf(Guid swapId, DbEntity.AppUser caller, Guid? clinicianId)
    {
        _context.ChangeTracker.Clear();
        var favorites = clinicianId is null ? [] : (await _context.ClinicianFavoriteFacility.AsNoTracking().Where(x => x.ClinicianId == clinicianId).Select(x => x.FacilityId).ToListAsync()).ToHashSet();
        return (await Query().FirstAsync(x => x.Id == swapId)).ToModel(caller, clinicianId, favorites, _dateService.CurrentDate, null);
    }
}
