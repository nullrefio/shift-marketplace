using System.Globalization;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Models;
using Nullref.ShiftMarketplace.Integrations.Documents;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Utilities;

/// <summary>The review as words and numbers: the layout the PDF and the email share, so they cannot say different things.</summary>
public static class BusinessReviewDocument
{
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");

    public static string Money(decimal value) => value.ToString("C0", Us);
    public static string Percent(decimal? value) => value is null ? "no data yet" : value.Value.ToString("0.#", Us) + "%";
    public static string Hours(decimal value) => value.ToString("#,0.#", Us);

    public static PdfDocument ToPdf(BusinessReviewModel r)
    {
        var sections = new List<PdfSection>
        {
            new("Summary", Summary(r)),
            new("Filling shifts", [
                $"Shifts posted: {r.Fill.Posted}. Filled: {r.Fill.Filled}. Left unfilled: {r.Fill.Unfilled}. Cancelled: {r.Fill.Cancelled}.",
                $"Fill rate: {Percent(r.Fill.FillRatePercent)}.",
                r.MedianHoursToFill is { } h ? $"Median time to fill: {Hours(h)} hours after posting." : "Median time to fill: no filled shifts yet.",
            ]),
            new("Hours and spend", [
                $"Hours billed: {Hours(r.Spend.BilledHours)} across {r.Spend.ShiftsWorked} shifts worked.",
                $"Spend: {Money(r.Spend.Revenue)}, including {Money(r.Spend.IncentiveSpend)} in incentives and {Money(r.Spend.CancellationFeeRevenue)} in cancellation fees.",
            ]),
            new("Savings against your baseline", SavingsLines(r)),
            new("Budget", BudgetLines(r)),
            new("Clinicians who worked most", r.TopClinicians.Count == 0
                ? ["No shifts were worked this month."]
                : r.TopClinicians.Select(x => $"{x.Name} ({x.Discipline}): {x.Shifts} shifts, {Hours(x.Hours)} hours{(x.IsFavorite ? ", on your favourites list" : string.Empty)}.").ToList()),
            new("Reliability", [
                $"Bookings: {r.Reliability.Bookings}. No-shows: {r.Reliability.NoShows}. Late cancellations by clinicians: {r.Reliability.LateCancels}. Late arrivals: {r.Reliability.LateCheckIns}.",
            ]),
            new("Where shifts went unfilled", r.UnmetHighlights.Count == 0 ? ["Every shift posted for the month was filled."] : r.UnmetHighlights),
        };
        return new PdfDocument($"{r.FacilityName}: business review", $"{r.MonthLabel}. Figures cover through {r.CoversThrough.ToString("MMM d, yyyy", Us)}.", sections);
    }

    public static List<string> Summary(BusinessReviewModel r)
    {
        var lines = new List<string>
        {
            $"{r.FacilityName} posted {r.Fill.Posted} shifts in {r.MonthLabel} and the fill rate was {Percent(r.Fill.FillRatePercent)}.",
            $"{Hours(r.Spend.BilledHours)} hours were billed for {Money(r.Spend.Revenue)}.",
        };
        if (r.Savings.Savings is { } saved)
            lines.Add(saved >= 0 ? $"That is {Money(saved)} less than the same hours would have cost at your baseline rates." : $"That is {Money(-saved)} more than the same hours would have cost at your baseline rates.");
        return lines;
    }

    private static List<string> SavingsLines(BusinessReviewModel r)
    {
        if (r.Savings.Savings is null)
            return ["No baseline rates are on file, so savings cannot be shown. Add them under Facilities."];
        var lines = new List<string>
        {
            $"Actual spend: {Money(r.Savings.Spend)}. The same hours at your baseline: {Money(r.Savings.BaselineCost ?? 0)}. Difference: {Money(r.Savings.Savings.Value)}.",
        };
        if (r.DisciplinesWithoutBaseline.Count > 0)
            lines.Add($"No baseline for {string.Join(", ", r.DisciplinesWithoutBaseline.Select(x => AnalyticsMath.Label(x)))}; those hours are left out of the comparison.");
        return lines;
    }

    private static List<string> BudgetLines(BusinessReviewModel r)
    {
        var withBudget = r.Budget.Where(x => x.Budget is not null).ToList();
        if (withBudget.Count == 0) return ["No budget was set for this month."];
        return withBudget.Select(x => $"{x.Name}: {Money(x.Projected)} against a budget of {Money(x.Budget!.Value)} ({Percent(x.ProjectedPercentOfBudget)}){(x.OverBudget ? ", over budget" : string.Empty)}.").ToList();
    }
}
