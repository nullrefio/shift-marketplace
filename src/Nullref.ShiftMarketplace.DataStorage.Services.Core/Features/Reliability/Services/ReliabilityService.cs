namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Reliability.Services;

/// <summary>Internal: recalculates a clinician's reliability score. No controller calls it, so the method carries no CQRS attribute.</summary>
public interface IReliabilityService
{
    /// <summary>Recalculates and saves the score from reliability events and ratings, in this one method. Returns the new score.</summary>
    Task<decimal> Recalculate(Guid clinicianId);
}

/// <summary>
/// The reliability score is 100 minus a penalty per recent event, plus or minus a small adjustment from how facilities rated the
/// clinician, clamped to 0-100. Only the last <see cref="WindowDays"/> days of events count, so one bad month fades. The weights are
/// scheduling signals, not a disciplinary policy (docs/worker-model.md): what follows from a low score is for counsel and HR.
/// </summary>
[ScopedLifetime]
public class ReliabilityService : ServiceBase, IReliabilityService
{
    public const int WindowDays = 180;
    public const decimal LateCancelPenalty = 10m;
    public const decimal NoShowPenalty = 25m;
    public const decimal LateCheckInPenalty = 3m;
    public const decimal RatingNeutral = 4m;
    public const decimal RatingWeight = 5m;
    public const decimal RatingAdjustmentLimit = 10m;

    public ReliabilityService(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<decimal> Recalculate(Guid clinicianId)
    {
        var clinician = await _context.Clinician.FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));
        var since = _dateService.CurrentDate.AddDays(-WindowDays);

        var events = await _context.ReliabilityEvent.AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId && x.OccurredTimestamp >= since)
            .Select(x => x.Kind)
            .ToListAsync();

        var ratings = await _context.ShiftRating.AsNoTracking()
            .Where(x => x.RatedParty == RatedPartyConstants.Clinician && x.Booking.ClinicianId == clinicianId)
            .Select(x => x.Stars)
            .ToListAsync();

        clinician.ReliabilityScore = Score(events, ratings);
        await _context.SaveChangesAsync();
        return clinician.ReliabilityScore;
    }

    /// <summary>The pure scoring rule, so it can be tested without a database.</summary>
    public static decimal Score(IReadOnlyCollection<ReliabilityEventConstants> events, IReadOnlyCollection<int> stars)
    {
        var score = 100m;
        foreach (var kind in events)
            score -= kind switch
            {
                ReliabilityEventConstants.LateCancel => LateCancelPenalty,
                ReliabilityEventConstants.NoShow => NoShowPenalty,
                ReliabilityEventConstants.LateCheckIn => LateCheckInPenalty,
                _ => 0m,
            };

        if (stars.Count > 0)
        {
            var adjustment = ((decimal)stars.Average() - RatingNeutral) * RatingWeight;
            score += Math.Clamp(adjustment, -RatingAdjustmentLimit, RatingAdjustmentLimit);
        }

        return Math.Round(Math.Clamp(score, 0m, 100m), 2, MidpointRounding.AwayFromZero);
    }
}
