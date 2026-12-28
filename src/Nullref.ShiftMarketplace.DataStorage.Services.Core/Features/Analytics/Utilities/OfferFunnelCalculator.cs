using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;

/// <summary>One clinician-and-shift pair an offer went to, and how far it got.</summary>
public sealed record OfferFact(Guid ShiftId, Guid ClinicianId, Guid FacilityId, string FacilityName, DisciplineConstants Discipline, NotificationChannelConstants Channel, bool Viewed, bool Acted, bool Booked, bool Worked);

/// <summary>
/// Offered, viewed, claimed or requested, booked, worked. The unit is the clinician-and-shift pair, so every step is a subset of the one
/// before it: acting on an offer counts as having looked at it even if no view was recorded.
/// </summary>
public static class OfferFunnelCalculator
{
    public static OfferFunnelRowModel Summarise(string key, string label, IReadOnlyCollection<OfferFact> offers)
    {
        var acted = offers.Where(x => x.Acted || x.Booked || x.Worked).ToList();
        var booked = acted.Where(x => x.Booked || x.Worked).ToList();
        return new OfferFunnelRowModel
        {
            Key = key,
            Label = label,
            Offered = offers.Count,
            Viewed = offers.Count(x => x.Viewed || x.Acted || x.Booked || x.Worked),
            Acted = acted.Count,
            Booked = booked.Count,
            Worked = booked.Count(x => x.Worked),
        };
    }

    public static OfferFunnelReportModel Report(IReadOnlyCollection<OfferFact> offers, AnalyticsGroupByConstants? by)
    {
        // A pair offered on two channels is one offer; only the channel cut counts a pair once per channel.
        var pairs = offers.DistinctBy(x => (x.ShiftId, x.ClinicianId)).ToList();
        var groups = by switch
        {
            AnalyticsGroupByConstants.Discipline => pairs.GroupBy(x => (Key: x.Discipline.ToString(), Label: AnalyticsMath.Label(x.Discipline))),
            AnalyticsGroupByConstants.Channel => offers.GroupBy(x => (Key: x.Channel.ToString(), Label: AnalyticsMath.Label(x.Channel))),
            _ => pairs.GroupBy(x => (Key: x.FacilityId.ToString(), Label: x.FacilityName)),
        };
        return new OfferFunnelReportModel
        {
            Totals = Summarise("All", "All", pairs),
            Rows = groups.Select(g => Summarise(g.Key.Key, g.Key.Label, g.ToList())).OrderBy(x => x.Label, StringComparer.Ordinal).ToList(),
        };
    }
}

/// <summary>A filled shift that had an escalation plan running, and the last step that had run when it was filled (null: none had).</summary>
public sealed record EscalationFillFact(Guid ShiftId, EscalationActionConstants? FilledAfter);

/// <summary>Counts filled shifts by the escalation step they were filled after, in plan order.</summary>
public static class EscalationFillCalculator
{
    private static readonly EscalationActionConstants[] Order =
    [
        EscalationActionConstants.Favorites, EscalationActionConstants.FloatPool, EscalationActionConstants.Agency,
        EscalationActionConstants.WidenRadius, EscalationActionConstants.AddIncentive, EscalationActionConstants.AlertStaff,
    ];

    public static EscalationFillReportModel Report(IReadOnlyCollection<EscalationFillFact> facts)
    {
        var total = facts.Count;
        var rows = new List<EscalationFillRowModel>();
        foreach (var action in Order)
        {
            var count = facts.Count(x => x.FilledAfter == action);
            if (count > 0) rows.Add(Row(action.ToString(), EscalationText.Label(action), count, total));
        }

        var none = facts.Count(x => x.FilledAfter is null);
        if (none > 0) rows.Insert(0, Row("None", "Before any step", none, total));
        return new EscalationFillReportModel { FilledTotal = total, Rows = rows };
    }

    private static EscalationFillRowModel Row(string key, string label, int count, int total)
        => new() { Key = key, Label = label, Filled = count, Percent = total == 0 ? 0m : Math.Round(100m * count / total, 1) };
}
