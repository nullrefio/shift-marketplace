using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Recommendation.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Recommendation.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Recommendation.Services;

public interface IRecommendationService
{
    [QueryMethod("Incentive")]
    Task<RecommendationModel> GetIncentive(Guid facilityId, RecommendationFilterModel filter);
}

/// <summary>
/// The recommended incentive shown while posting. Anyone who can post for the facility can ask; the answer is counts and
/// rates over the last 90 days, never another facility's name.
/// </summary>
[ScopedLifetime]
public class RecommendationService : ServiceBase, IRecommendationService
{
    public const int HistoryDays = 90;

    private readonly IAnalyticsFactSource _facts;

    public RecommendationService(IServiceConfiguration serviceConfiguration, IAnalyticsFactSource facts)
        : base(serviceConfiguration)
    {
        _facts = facts.ThrowIfArgumentNull();
    }

    public async Task<RecommendationModel> GetIncentive(Guid facilityId, RecommendationFilterModel filter)
    {
        await RequirePermission(PermissionConstants.ShiftPost);
        var facility = await GetVisibleFacility(facilityId);

        var zone = DateTimeZoneProviders.Tzdb[facility.TimeZoneId];
        var today = _dateService.CurrentDate.ToLocalDateTime().Date;
        var history = await _facts.LoadShifts(today.PlusDays(-HistoryDays), today, null);

        // How far ahead this shift would be posted, from now to its start in the facility's own zone.
        var start = filter.Start.InZoneLeniently(zone).ToDateTimeUtc();
        var lead = LeadTimes.Of(start - _dateService.CurrentDate);
        return IncentiveRecommender.Recommend(history, facility.Id, facility.Name, filter.Discipline, ShiftService.ShiftTypeOf(filter.Start.TimeOfDay), lead);
    }
}
