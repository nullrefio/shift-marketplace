namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Utilities;

/// <summary>
/// When a step is due for a shift. A step is due once the time since posting reaches its "after posting" minutes, or the time left before
/// the start falls to its "before the start" minutes, whichever happens first. Pure, so the job, the timeline and
/// the seed all read the schedule the same way.
/// </summary>
public static class EscalationSchedule
{
    /// <summary>The instant a step becomes due, or null when it has no trigger.</summary>
    public static DateTime? DueAt(DateTime posted, DateTime start, int? minutesAfterPost, int? minutesBeforeStart)
    {
        DateTime? afterPost = minutesAfterPost is { } a ? posted.AddMinutes(a) : null;
        DateTime? beforeStart = minutesBeforeStart is { } b ? start.AddMinutes(-b) : null;
        if (afterPost is null) return beforeStart;
        if (beforeStart is null) return afterPost;
        return afterPost < beforeStart ? afterPost : beforeStart;
    }

    public static bool IsDue(DateTime now, DateTime posted, DateTime start, int? minutesAfterPost, int? minutesBeforeStart)
        => DueAt(posted, start, minutesAfterPost, minutesBeforeStart) is { } due && due <= now;

    /// <summary>The plan a facility is shown before it has saved one: the order the product page describes.</summary>
    public static List<DbEntity.FacilityEscalationStep> SuggestedSteps(Guid facilityId) =>
    [
        Step(facilityId, 1, EscalationActionConstants.Favorites, 0, null, 0),
        Step(facilityId, 2, EscalationActionConstants.FloatPool, 30, null, 0),
        Step(facilityId, 3, EscalationActionConstants.Agency, 120, 48 * 60, 0),
        Step(facilityId, 4, EscalationActionConstants.WidenRadius, null, 24 * 60, 50),
        Step(facilityId, 5, EscalationActionConstants.AddIncentive, null, 12 * 60, 50),
        Step(facilityId, 6, EscalationActionConstants.AlertStaff, null, 6 * 60, 0),
    ];

    /// <summary>The most escalation adds by default.</summary>
    public const decimal SuggestedIncentiveCap = 150m;

    private static DbEntity.FacilityEscalationStep Step(Guid facilityId, int position, EscalationActionConstants action, int? afterPost, int? beforeStart, decimal amount)
        => new() { FacilityId = facilityId, Position = position, Action = action, MinutesAfterPost = afterPost, MinutesBeforeStart = beforeStart, Amount = amount };
}

public static class EscalationText
{
    public static string Label(EscalationActionConstants action) => action switch
    {
        EscalationActionConstants.Favorites => "Offered to favourites",
        EscalationActionConstants.FloatPool => "Offered to the float pool",
        EscalationActionConstants.Agency => "Offered to all eligible clinicians",
        EscalationActionConstants.WidenRadius => "Travel radius widened",
        EscalationActionConstants.AddIncentive => "Incentive added",
        EscalationActionConstants.AlertStaff => "Agency team alerted",
        _ => "Step",
    };
}
