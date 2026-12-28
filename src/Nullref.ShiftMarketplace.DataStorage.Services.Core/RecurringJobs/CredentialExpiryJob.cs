using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

/// <summary>Sends credential expiry reminders at 30, 14 and 7 days.</summary>
public class CredentialExpiryJob : RecurringJobBase
{
    private readonly ICredentialExpiryReminder _reminder;

    public CredentialExpiryJob(IServiceConfiguration serviceConfiguration, ICredentialExpiryReminder reminder)
        : base(serviceConfiguration)
    {
        _reminder = reminder.ThrowIfArgumentNull();
    }

    /// <summary>Daily at 07:00.</summary>
    public override string CronExpression => "0 0 7 * * *";

    public override Task Process() => _reminder.SendDue();
}
