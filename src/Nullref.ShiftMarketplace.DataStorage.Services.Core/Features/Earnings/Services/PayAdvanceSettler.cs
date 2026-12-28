using Microsoft.EntityFrameworkCore;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Services;

/// <summary>Pays out the instant pay advances that have been requested. Internal: the recurring job calls it. Not a <c>*Service</c>, so the CQRS convention does not list it.</summary>
public interface IPayAdvanceSettler
{
    /// <summary>Sends each requested advance at least <paramref name="minimumAge"/> old to the payout provider, oldest first. Returns how many it settled.</summary>
    Task<int> Settle(TimeSpan minimumAge, int maxAdvances);
}

[ScopedLifetime]
public class PayAdvanceSettler : ServiceBase, IPayAdvanceSettler
{
    private readonly IPayoutProvider _provider;
    private readonly INotificationService _notifications;
    private readonly IAuditRecorder _audit;

    public PayAdvanceSettler(IServiceConfiguration serviceConfiguration, IPayoutProvider provider, INotificationService notifications, IAuditRecorder audit)
        : base(serviceConfiguration)
    {
        _provider = provider.ThrowIfArgumentNull();
        _notifications = notifications.ThrowIfArgumentNull();
        _audit = audit.ThrowIfArgumentNull();
    }

    public async Task<int> Settle(TimeSpan minimumAge, int maxAdvances)
    {
        var now = _dateService.CurrentDate;
        var due = await _context.PayAdvance.Where(x => x.Status == PayAdvanceStatusConstants.Requested && x.RequestedTimestamp <= now - minimumAge)
            .Include(x => x.Clinician).Include(x => x.BookingList)
            .OrderBy(x => x.RequestedTimestamp).Take(maxAdvances).ToListAsync();

        foreach (var advance in due)
        {
            var result = await _provider.Send(advance.Id, advance.Amount - advance.Fee, advance.DestinationLabel);
            if (result.Succeeded)
            {
                advance.Status = PayAdvanceStatusConstants.Paid;
                advance.PaidTimestamp = now;
                advance.ProviderReference = result.Reference;
            }
            else
            {
                // A refused payout frees the shifts to be advanced again.
                advance.Status = PayAdvanceStatusConstants.Failed;
                _context.PayAdvanceBooking.RemoveRange(advance.BookingList);
            }

            await _context.SaveChangesAsync();
            await _audit.Record(new AuditEntry(result.Succeeded ? "PayAdvancePaid" : "PayAdvanceFailed", nameof(DbEntity.PayAdvance), advance.Id, null,
                $"{advance.Amount:C2} to {advance.DestinationLabel}{(result.Succeeded ? string.Empty : $": {result.Reason}")}"));

            var c = advance.Clinician;
            await _notifications.Send(new NotificationRequest(
                NotificationKindConstants.PayAdvancePaid, c.Id, c.AppUserId, null, $"{c.FirstName} {c.LastName}", c.Email,
                result.Succeeded ? "Your instant pay was sent" : "Your instant pay did not go through",
                result.Succeeded
                    ? $"{advance.Amount - advance.Fee:C2} was sent to {advance.DestinationLabel} ({advance.Amount:C2} less the {advance.Fee:C2} fee). The rest of your pay for those shifts arrives with the regular payroll."
                    : $"We could not send {advance.Amount:C2} to {advance.DestinationLabel}. Your shifts are still available for instant pay."));
        }

        return due.Count;
    }
}
