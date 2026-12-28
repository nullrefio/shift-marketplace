using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

/// <summary>Pays out requested instant pay advances within about a minute.</summary>
public class PayAdvanceJob : RecurringJobBase
{
    /// <summary>An advance waits this long after the request, so the clinician sees "requested" before "paid".</summary>
    internal static readonly TimeSpan MinimumAge = TimeSpan.FromSeconds(20);

    private readonly IPayAdvanceSettler _settler;

    public PayAdvanceJob(IServiceConfiguration serviceConfiguration, IPayAdvanceSettler settler)
        : base(serviceConfiguration)
    {
        _settler = settler.ThrowIfArgumentNull();
    }

    /// <summary>Every minute.</summary>
    public override string CronExpression => "0 * * * * *";

    public override Task Process() => _settler.Settle(MinimumAge, 100);
}
