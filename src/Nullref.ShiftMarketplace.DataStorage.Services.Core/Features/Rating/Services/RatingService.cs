using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Rating.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Rating.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Reliability.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Rating.Services;

public interface IRatingService
{
    [QueryMethod]
    Task<List<RatingModel>> List(Guid bookingId);
    [CommandMethod]
    Task<RatingModel> Create(Guid bookingId, SaveRatingModel model);
}

/// <summary>
/// After a shift is completed the facility rates the clinician and the clinician rates the facility (1-5, optional note), once each.
/// A rating of a clinician feeds their reliability score. Facility users act only on their own facility's bookings.
/// </summary>
[ScopedLifetime]
public class RatingService : ServiceBase, IRatingService
{
    private readonly IReliabilityService _reliability;

    public RatingService(IServiceConfiguration serviceConfiguration, IReliabilityService reliability)
        : base(serviceConfiguration)
    {
        _reliability = reliability.ThrowIfArgumentNull();
    }

    public async Task<List<RatingModel>> List(Guid bookingId)
    {
        var caller = await RequirePermission(PermissionConstants.RatingSubmit);
        var booking = await ScopedBooking(caller, bookingId);

        var items = await _context.ShiftRating.AsNoTracking().Where(x => x.BookingId == booking.Id).ToListAsync();
        // A clinician sees only the rating they gave; the facility's rating of them is not shown back (it feeds the score).
        if (caller.Role == UserRoleConstants.Clinician)
            items = items.Where(x => x.RatedParty == RatedPartyConstants.Facility).ToList();
        return items.Select(x => x.ToModel()).ToList();
    }

    public async Task<RatingModel> Create(Guid bookingId, SaveRatingModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.RatingSubmit);
        var booking = await ScopedBooking(caller, bookingId);
        if (booking.Status != BookingStatusConstants.Completed)
            throw new RequestValidationException(nameof(bookingId), "A shift can be rated once it is completed.");

        // The clinician rates the facility; a facility user rates the clinician.
        var party = caller.Role == UserRoleConstants.Clinician ? RatedPartyConstants.Facility : RatedPartyConstants.Clinician;
        await _context.ShiftRating.AnyAsync(x => x.BookingId == bookingId && x.RatedParty == party).ThrowIfExistsAsync(nameof(_context.ShiftRating));

        var entity = new DbEntity.ShiftRating { BookingId = bookingId, RatedParty = party, Stars = model.Stars, Note = model.Note };
        _context.AddItem(entity);
        await _context.SaveChangesAsync();

        if (party == RatedPartyConstants.Clinician)
            await _reliability.Recalculate(booking.ClinicianId);

        return entity.ToModel();
    }

    /// <summary>The booking if the caller is its clinician or works for its facility; otherwise a 404.</summary>
    private async Task<DbEntity.Booking> ScopedBooking(DbEntity.AppUser caller, Guid bookingId)
    {
        var query = _context.Booking.AsNoTracking().Where(x => x.Id == bookingId);

        if (caller.Role == UserRoleConstants.Clinician)
        {
            var clinicianId = await GetCallerClinicianId();
            query = query.Where(x => x.ClinicianId == clinicianId);
        }
        else
        {
            var facilityId = await GetCallerFacilityId();
            query = query.Where(x => x.Shift.FacilityId == facilityId);
        }

        return await query.FirstOrDefaultAsync().ThrowIfNotFoundAsync(nameof(_context.Booking));
    }

}
