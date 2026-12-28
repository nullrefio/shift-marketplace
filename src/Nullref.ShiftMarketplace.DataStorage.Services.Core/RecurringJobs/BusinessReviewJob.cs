using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

/// <summary>
/// On the first day of each month, emails every facility's managers the review for the month that just ended.
/// "First day" and the hour are the facility's own, so a facility in Pacific time is not told at 5 pm the evening before. It runs every hour and
/// each facility is told once: <see cref="IBusinessReviewService.DeliverScheduled"/> records the send and skips a month already sent.
/// </summary>
public class BusinessReviewJob : RecurringJobBase
{
    /// <summary>The local hour a facility's review goes out, so it is waiting at the start of the working day.</summary>
    internal const int SendHour = 7;

    private readonly IBusinessReviewService _reviews;

    public BusinessReviewJob(IServiceConfiguration serviceConfiguration, IBusinessReviewService reviews)
        : base(serviceConfiguration)
    {
        _reviews = reviews.ThrowIfArgumentNull();
    }

    /// <summary>Every hour on the hour, UTC.</summary>
    public override string CronExpression => "0 0 * * * *";

    public override async Task Process()
    {
        var facilities = await _context.Facility.AsNoTracking().Where(x => x.IsActive).Select(x => new { x.Id, x.TimeZoneId }).ToListAsync();
        foreach (var facility in facilities)
        {
            var zone = DateTimeZoneProviders.Tzdb.GetZoneOrNull(facility.TimeZoneId) ?? DateTimeZone.Utc;
            var local = Instant.FromDateTimeUtc(DateTime.SpecifyKind(_dateService.CurrentDate, DateTimeKind.Utc)).InZone(zone).LocalDateTime;
            if (local.Day != 1 || local.Hour < SendHour) continue;
            try
            {
                await _reviews.DeliverScheduled(facility.Id, ValueCalculator.MonthStart(local.Date).PlusMonths(-1));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Business review for facility {FacilityId} failed", facility.Id);
            }
        }
    }
}
