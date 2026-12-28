using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

/// <summary>
/// Climbs the escalation plan of every open shift whose facility has one on: the due steps are applied once each,
/// the newly reached clinicians are offered the shift, and the incentive never goes past the plan's limit. Running it again changes nothing.
/// </summary>
public class EscalationJob : RecurringJobBase
{
    /// <summary>The most shifts one run looks at, soonest start first, so a large backlog is worked off over a few runs.</summary>
    internal const int BatchSize = 100;

    private readonly IEscalationEngine _engine;

    public EscalationJob(IServiceConfiguration serviceConfiguration, IEscalationEngine engine)
        : base(serviceConfiguration)
    {
        _engine = engine.ThrowIfArgumentNull();
    }

    /// <summary>Every five minutes.</summary>
    public override string CronExpression => "0 */5 * * * *";

    public override Task Process() => _engine.AdvanceOpenShifts(BatchSize);
}
