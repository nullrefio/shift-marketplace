using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftMessage.Utilities;
using Microsoft.EntityFrameworkCore;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftMessage.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftMessage.Services;

public interface IShiftMessageService
{
    [QueryMethod]
    Task<List<ShiftMessageModel>> List(Guid bookingId);

    [CommandMethod("Send")]
    Task<ShiftMessageModel> Send(Guid bookingId, CreateShiftMessageModel model);
}

/// <summary>
/// The thread about one booking. Participants: the booked clinician, the facility's own users, and agency staff.
/// Reading needs <c>ShiftView</c> (or being the clinician); writing needs <c>ShiftPost</c> (or being the clinician), so a viewer reads but cannot write.
/// Anyone else gets a 404, so the endpoint does not say which bookings exist. A new message notifies the other side with <c>MessageReceived</c>.
/// </summary>
[ScopedLifetime]
public class ShiftMessageService : ServiceBase, IShiftMessageService
{
    private const int PreviewLength = 200;

    private readonly INotificationService _notifications;

    public ShiftMessageService(IServiceConfiguration serviceConfiguration, INotificationService notifications) : base(serviceConfiguration)
    {
        _notifications = notifications.ThrowIfArgumentNull();
    }

    public async Task<List<ShiftMessageModel>> List(Guid bookingId)
    {
        var (caller, booking) = await Participant(bookingId, write: false);
        var items = await _context.ShiftMessage.AsNoTracking().Where(x => x.BookingId == booking.Id).OrderBy(x => x.SentTimestamp).ThenBy(x => x.Id).ToListAsync();
        return items.Select(x => x.ToModel(caller)).ToList();
    }

    public async Task<ShiftMessageModel> Send(Guid bookingId, CreateShiftMessageModel model)
    {
        model.Validate();
        var (caller, booking) = await Participant(bookingId, write: true);
        if (booking.Status is not (BookingStatusConstants.Confirmed or BookingStatusConstants.CheckedIn or BookingStatusConstants.Completed))
            throw new RequestValidationException(nameof(bookingId), "This booking is no longer active, so it has no thread.");

        var isClinician = caller.Role == UserRoleConstants.Clinician;
        var senderName = isClinician ? $"{booking.Clinician.FirstName} {booking.Clinician.LastName}" : caller.DisplayName;
        var message = new DbEntity.ShiftMessage
        {
            BookingId = booking.Id, FacilityId = booking.Shift.FacilityId, SenderUserId = caller.Id, SenderRole = caller.Role,
            SenderName = senderName, Body = model.Body, SentTimestamp = _dateService.CurrentDate,
        };
        _context.AddItem(message);
        await _context.SaveChangesAsync();

        await Notify(booking, senderName, isClinician, model.Body);
        return message.ToModel(caller);
    }

    /// <summary>The booking and the caller, when the caller is one of the thread's participants (404 when not, 403 when their role may not do this).</summary>
    private async Task<(DbEntity.AppUser Caller, DbEntity.Booking Booking)> Participant(Guid bookingId, bool write)
    {
        var caller = await GetCaller();
        var booking = await _context.Booking.AsNoTracking().Include(x => x.Clinician).Include(x => x.Shift)
            .FirstOrDefaultAsync(x => x.Id == bookingId).ThrowIfNotFoundAsync(nameof(_context.Booking));

        if (caller.Role == UserRoleConstants.Clinician)
        {
            if (await GetCallerClinicianId() != booking.ClinicianId)
                throw new EntityNotFoundException(nameof(_context.Booking));
            return (caller, booking);
        }

        if (!RolePermissions.Has(caller.Role, write ? PermissionConstants.ShiftPost : PermissionConstants.ShiftView))
            throw new ForbiddenException();
        if (!RolePermissions.IsStaff(caller.Role) && await GetCallerFacilityId() != booking.Shift.FacilityId)
            throw new EntityNotFoundException(nameof(_context.Booking));
        return (caller, booking);
    }

    private async Task Notify(DbEntity.Booking booking, string senderName, bool fromClinician, string body)
    {
        var shift = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == booking.ShiftId);
        var preview = body.Length > PreviewLength ? body[..PreviewLength] + "..." : body;
        var subject = $"New message from {senderName} about {shift.Facility.Name}, {NotificationTemplates.WhenShort(shift)}";

        if (fromClinician)
        {
            var recipients = await _context.FacilityUser.AsNoTracking()
                .Where(x => x.FacilityId == shift.FacilityId && x.AppUser.IsActive)
                .Select(x => new { x.AppUserId, x.AppUser.DisplayName, x.AppUser.Email })
                .ToListAsync();
            foreach (var r in recipients)
                await _notifications.Send(new NotificationRequest(NotificationKindConstants.MessageReceived, null, r.AppUserId, shift.Id, r.DisplayName, r.Email, subject, preview, NotificationTemplates.Fields(shift)));
        }
        else
        {
            await _notifications.Send(NotificationTemplates.ToClinician(NotificationKindConstants.MessageReceived, booking.Clinician, shift, subject, preview));
        }
    }

}
