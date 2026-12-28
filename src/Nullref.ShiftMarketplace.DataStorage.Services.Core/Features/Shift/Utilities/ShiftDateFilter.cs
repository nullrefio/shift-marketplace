using System.Linq.Expressions;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;

/// <summary>
/// Filters shifts by a date range on the facility's wall clock (decision D7). A shift is stored as a UTC instant plus its own zone, so
/// "the 20th" is a different UTC window in each zone (and 23 or 25 hours long on a daylight-saving day). The range is therefore built per
/// zone as <c>zone = z AND start in [local midnight of From, local midnight after To)</c> and the zones are or-ed together.
/// </summary>
public static class ShiftDateFilter
{
    public static Expression<Func<DbEntity.Shift, bool>> LocalDateRange(IEnumerable<string> timeZoneIds, LocalDate? from, LocalDate? to)
    {
        var parameter = Expression.Parameter(typeof(DbEntity.Shift), "x");
        Expression? body = null;

        foreach (var zoneId in timeZoneIds.Distinct())
        {
            var zone = DateTimeZoneProviders.Tzdb[zoneId];
            Expression clause = Expression.Equal(Expression.Property(parameter, nameof(DbEntity.Shift.TimeZoneId)), Expression.Constant(zoneId));
            var start = Expression.Property(parameter, nameof(DbEntity.Shift.StartTimestamp));

            if (from is not null)
            {
                var fromUtc = from.Value.AtStartOfDayInZone(zone).ToInstant().ToDateTimeUtc();
                clause = Expression.AndAlso(clause, Expression.GreaterThanOrEqual(start, Expression.Constant(fromUtc)));
            }
            if (to is not null)
            {
                var beforeUtc = to.Value.PlusDays(1).AtStartOfDayInZone(zone).ToInstant().ToDateTimeUtc();
                clause = Expression.AndAlso(clause, Expression.LessThan(start, Expression.Constant(beforeUtc)));
            }

            body = body is null ? clause : Expression.OrElse(body, clause);
        }

        // No zones means no shifts at all, so the range matches nothing.
        return Expression.Lambda<Func<DbEntity.Shift, bool>>(body ?? Expression.Constant(false), parameter);
    }
}
