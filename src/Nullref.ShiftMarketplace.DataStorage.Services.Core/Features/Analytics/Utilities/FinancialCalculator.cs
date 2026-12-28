using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;

/// <summary>
/// Revenue, pay cost, margin and missed revenue (decision P1, P2, P3, P8). Revenue is bill rate times billed hours plus the incentive
/// (billed to the facility on its own line) plus cancellation fees plus platform fees; pay cost is pay rate times billed hours plus the incentive,
/// which passes straight through, so the incentive moves revenue and pay cost together and never the margin. Only worked shifts earn;
/// a shift's cancellation fee counts whatever the shift's own status. Missed revenue is the bill rate on the full scheduled hours of a missed shift.
/// </summary>
public static class FinancialCalculator
{
    public static FinancialRowModel Summarise(string key, string label, IReadOnlyCollection<ShiftFact> facts, bool includeMargin)
    {
        var worked = facts.Where(x => x.WasWorked).ToList();
        var billedRevenue = worked.Sum(x => x.BillRate * x.BilledHours);
        var incentive = worked.Sum(x => x.IncentiveAmount);
        var fees = facts.Sum(x => x.CancellationFees);
        var platform = facts.Sum(x => x.PlatformFee);
        var revenue = billedRevenue + incentive + fees + platform;
        var payCost = worked.Sum(x => x.PayRate * x.BilledHours) + incentive;
        var missed = facts.Where(x => x.IsMissed).ToList();
        var margin = revenue - payCost;

        return new FinancialRowModel
        {
            Key = key,
            Label = label,
            ShiftsWorked = worked.Count,
            BilledHours = Math.Round(worked.Sum(x => x.BilledHours), 2),
            FloatPoolHours = Math.Round(worked.Where(x => x.IsFloatPool).Sum(x => x.BilledHours), 2),
            Revenue = AnalyticsMath.Money(revenue),
            PayCost = includeMargin ? AnalyticsMath.Money(payCost) : null,
            GrossMargin = includeMargin ? AnalyticsMath.Money(margin) : null,
            MarginPercent = includeMargin ? AnalyticsMath.Percent(margin, revenue) : null,
            IncentiveSpend = AnalyticsMath.Money(incentive),
            CancellationFeeRevenue = AnalyticsMath.Money(fees),
            PlatformFees = AnalyticsMath.Money(platform),
            MissedRevenue = AnalyticsMath.Money(missed.Sum(x => x.BillRate * x.GrossHours)),
            MissedShifts = missed.Count,
        };
    }

    public static FinancialReportModel Report(IReadOnlyCollection<ShiftFact> facts, AnalyticsGroupByConstants? by, bool includeMargin)
        => new()
        {
            Totals = Summarise("All", "All", facts, includeMargin),
            Rows = AnalyticsGrouping.Group(facts, by).Select(g => Summarise(g.Key, g.Label, g.Facts, includeMargin)).ToList(),
        };
}
