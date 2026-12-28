using Microsoft.EntityFrameworkCore;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Services;

/// <summary>Sends the expiry reminders. Internal to the jobs, so it is not a <c>*Service</c>.</summary>
public interface ICredentialExpiryReminder
{
    /// <summary>Returns how many reminders went out.</summary>
    Task<int> SendDue();
}

/// <summary>
/// Tells a clinician their credential runs out in 30, 14 and 7 days, once each: <c>LastReminderDays</c> remembers the smallest one sent for the current
/// expiry date, and the reviewer renewing the credential clears it.
/// </summary>
[ScopedLifetime]
public class CredentialExpiryReminder : ServiceBase, ICredentialExpiryReminder
{
    private readonly INotificationService _notifications;

    public CredentialExpiryReminder(IServiceConfiguration serviceConfiguration, INotificationService notifications) : base(serviceConfiguration)
    {
        _notifications = notifications.ThrowIfArgumentNull();
    }

    public async Task<int> SendDue()
    {
        var today = DateOnly.FromDateTime(_dateService.CurrentDate);
        var due = await _context.ClinicianCredentialSnapshot.Include(x => x.Clinician)
            .Where(x => x.ExpiresOn != null && x.ExpiresOn >= today && x.ExpiresOn <= today.AddDays(30) && x.Status == CredentialStatusConstants.Current && x.Clinician.IsActive)
            .ToListAsync();

        var sent = 0;
        foreach (var s in due)
        {
            var left = s.ExpiresOn!.Value.DayNumber - today.DayNumber;
            var step = left <= 7 ? 7 : left <= 14 ? 14 : 30;
            if (s.LastReminderDays is { } last && last <= step)
                continue;

            var name = s.CredentialType == CredentialTypeConstants.Certification ? $"{s.Certification?.ToString().ToUpperInvariant()} certification" : $"{s.State} license";
            var c = s.Clinician;
            s.LastReminderDays = step;
            await _context.SaveChangesAsync();
            await _notifications.Send(new NotificationRequest(NotificationKindConstants.CredentialExpiring, c.Id, c.AppUserId, null, $"{c.FirstName} {c.LastName}", c.Email,
                $"Your {name} expires in {left} days",
                $"Your {name} expires on {s.ExpiresOn:MMM d, yyyy}. Upload the renewed one before then so you can keep taking shifts."));
            sent++;
        }

        return sent;
    }
}
