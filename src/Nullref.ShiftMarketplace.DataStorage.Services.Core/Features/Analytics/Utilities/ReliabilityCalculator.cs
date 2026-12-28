using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;

/// <summary>
/// No-show, late-cancel and late-check-in rates over the bookings that came due (worked, no-show, or cancelled by the clinician;
/// a booking the facility cancelled says nothing about the clinician). A late cancel is a clinician cancellation inside the facility's
/// window; a late check-in is one after the facility's grace period. Revenue lost to no-shows is the bill rate on the full scheduled hours.
/// </summary>
public static class ReliabilityCalculator
{
    public static ReliabilityRowModel Summarise(string key, string label, IReadOnlyCollection<BookingFact> bookings)
    {
        var due = bookings.Where(x => x.Status is BookingStatusConstants.Completed or BookingStatusConstants.NoShow or BookingStatusConstants.CancelledByClinician).ToList();
        var worked = due.Count(x => x.Status == BookingStatusConstants.Completed);
        var noShows = due.Where(x => x.Status == BookingStatusConstants.NoShow).ToList();
        var lateCancels = due.Count(x => x.IsLateCancel);
        var lateCheckIns = due.Count(x => x.IsLateCheckIn);
        return new ReliabilityRowModel
        {
            Key = key,
            Label = label,
            Bookings = due.Count,
            NoShows = noShows.Count,
            NoShowPercent = AnalyticsMath.Percent(noShows.Count, due.Count),
            LateCancels = lateCancels,
            LateCancelPercent = AnalyticsMath.Percent(lateCancels, due.Count),
            LateCheckIns = lateCheckIns,
            LateCheckInPercent = AnalyticsMath.Percent(lateCheckIns, worked),
            RevenueLostToNoShows = AnalyticsMath.Money(noShows.Sum(x => x.BillRate * x.GrossHours)),
        };
    }

    public static ReliabilityReportModel Report(IReadOnlyCollection<BookingFact> bookings, AnalyticsGroupByConstants? by)
    {
        var byClinician = by == AnalyticsGroupByConstants.Clinician;
        var groups = byClinician
            ? bookings.GroupBy(x => (Key: x.ClinicianId.ToString(), Label: x.ClinicianName))
            : bookings.GroupBy(x => (Key: x.FacilityId.ToString(), Label: x.FacilityName));
        return new ReliabilityReportModel
        {
            Totals = Summarise("All", "All", bookings),
            Rows = groups.Select(g => Summarise(g.Key.Key, g.Key.Label, g.ToList()))
                .OrderByDescending(x => x.NoShows + x.LateCancels).ThenBy(x => x.Label, StringComparer.Ordinal)
                .Take(byClinician ? 50 : int.MaxValue)
                .ToList(),
        };
    }
}
