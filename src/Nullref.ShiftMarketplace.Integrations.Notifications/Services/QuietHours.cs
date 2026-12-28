using NodaTime;

namespace Nullref.ShiftMarketplace.Integrations.Notifications.Services;

/// <summary>Texts are not sent overnight. The window is in the recipient's own time zone.</summary>
public static class QuietHours
{
    /// <summary>The UTC instant the window ends when <paramref name="nowUtc"/> falls inside it; null when a text may go now.</summary>
    public static DateTime? ReleaseAt(DateTime nowUtc, string timeZoneId, int startHour, int endHour)
    {
        if (startHour == endHour) return null;

        var zone = DateTimeZoneProviders.Tzdb.GetZoneOrNull(timeZoneId) ?? DateTimeZone.Utc;
        var local = LocalDateTime.FromDateTime(nowUtc).InUtc().WithZone(zone).LocalDateTime;
        var hour = local.Hour;

        // Overnight window (21 to 8) wraps midnight; a daytime window (13 to 15) does not.
        var inside = startHour > endHour ? hour >= startHour || hour < endHour : hour >= startHour && hour < endHour;
        if (!inside) return null;

        var endDate = startHour > endHour && hour >= startHour ? local.Date.PlusDays(1) : local.Date;
        var end = endDate.At(new LocalTime(endHour, 0));
        return zone.AtLeniently(end).ToInstant().ToDateTimeUtc();
    }
}
