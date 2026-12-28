using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Utilities;

namespace Nullref.ShiftMarketplace.MockData;

public sealed partial class MockDataGenerator
{
    /// <summary>
    /// Escalation plans. Most facilities run the suggested plan, one a conservative plan and one leaves it off, so all three show on the
    /// settings page. The open shifts of the facilities with a plan then get the steps that are already due recorded as history, with their real effect on the
    /// shift and their real audience but no messages, so the board's timeline has something to show on the first screen.
    /// </summary>
    private async Task SeedEscalation()
    {
        var facilities = await _context.Facility.AsNoTracking().OrderBy(x => x.Name).Select(x => new { x.Id, x.Name }).ToListAsync();
        foreach (var (facilityId, name) in facilities.Select(f => (f.Id, f.Name)))
        {
            // Harbor View Medical runs a conservative plan (favourites, then everyone four hours later, then an alert) and Gulf Breeze Hospital keeps escalation off.
            var conservative = name == "Harbor View Medical";
            _context.AddItem(new FacilityEscalationPolicy
            {
                FacilityId = facilityId, IsEnabled = name != "Gulf Breeze Hospital", IncentiveCap = conservative ? 50m : EscalationSchedule.SuggestedIncentiveCap,
            });
            _context.FacilityEscalationStep.AddRange(conservative
                ?
                [
                    new FacilityEscalationStep { FacilityId = facilityId, Position = 1, Action = EscalationActionConstants.Favorites, MinutesAfterPost = 0, Amount = 0 },
                    new FacilityEscalationStep { FacilityId = facilityId, Position = 2, Action = EscalationActionConstants.Agency, MinutesAfterPost = 240, MinutesBeforeStart = 24 * 60, Amount = 0 },
                    new FacilityEscalationStep { FacilityId = facilityId, Position = 3, Action = EscalationActionConstants.AlertStaff, MinutesBeforeStart = 4 * 60, Amount = 0 },
                ]
                : EscalationSchedule.SuggestedSteps(facilityId));
        }

        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
        await Get<IEscalationEngine>().AdvanceOpenShifts(int.MaxValue, recordOnly: true);
        _context.ChangeTracker.Clear();
        await SeedEscalationFillHistory();
    }

    /// <summary>The plan steps in the order the plan runs them, which is also the order the "Filled at which step" report lists them.</summary>
    private static readonly EscalationActionConstants[] s_fillSteps =
    [
        EscalationActionConstants.Favorites, EscalationActionConstants.FloatPool, EscalationActionConstants.Agency,
        EscalationActionConstants.WidenRadius, EscalationActionConstants.AddIncentive, EscalationActionConstants.AlertStaff,
    ];

    /// <summary>
    /// Which step each seeded filled shift was filled after, as an index into <see cref="s_fillSteps"/>. Most shifts fill on the first offer and a few need
    /// everything, so the report's bars have a believable shape.
    /// </summary>
    private static readonly int[] s_fillPattern = [0, 0, 0, 0, 0, 0, 1, 1, 2, 2, 2, 2, 3, 3, 4, 5];

    /// <summary>
    /// Escalation history for shifts that are already filled (the engine only writes it for open shifts), so the executive overview's "Filled at which step"
    /// report has data. Each recent filled shift at a facility with escalation on gets the steps up to the one it filled after, spread between the time it was
    /// posted and the time it was first booked. Marked <c>IsHistory</c>: no messages went out for them.
    /// </summary>
    private async Task SeedEscalationFillHistory()
    {
        var enabled = await _context.FacilityEscalationPolicy.AsNoTracking().Where(x => x.IsEnabled).Select(x => x.FacilityId).ToListAsync();
        var shifts = await _context.Shift.AsNoTracking()
            .Where(x => enabled.Contains(x.FacilityId) && x.PostedTimestamp != null && x.FilledTimestamp != null
                && !_context.ShiftEscalationEvent.Any(e => e.ShiftId == x.Id))
            .OrderByDescending(x => x.StartTimestamp)
            .Select(x => new { x.Id, Posted = x.PostedTimestamp!.Value, Filled = x.FilledTimestamp!.Value })
            .Take(150)
            .ToListAsync();

        for (var i = 0; i < shifts.Count; i++)
        {
            var shift = shifts[i];
            var last = s_fillPattern[i % s_fillPattern.Length];
            var span = shift.Filled - shift.Posted;
            for (var step = 0; step <= last; step++)
            {
                var action = s_fillSteps[step];
                _context.AddItem(new ShiftEscalationEvent
                {
                    ShiftId = shift.Id, Action = action, Position = step + 1,
                    AppliedTimestamp = shift.Posted + span * (step + 1) / (last + 2),
                    AudienceCount = action == EscalationActionConstants.AlertStaff ? 3 : 4 + step * 6,
                    Summary = $"{EscalationText.Label(action)} (seeded history)",
                    IsHistory = true,
                });
            }
        }

        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
    }
}
