using NodaTime;
using NodaTime.TimeZones;

namespace Nullref.ShiftMarketplace.Infrastructure;

/// <summary>
/// Time arithmetic for shifts, all in the facility's time zone (decision D7): a shift is a pair of instants plus a zone.
/// Pure functions; no clock, no database.
/// </summary>
public static class FacilityCalendar
{
    /// <summary>
    /// Turns a facility-local wall-clock time into the instant it denotes. A time that occurs twice
    /// (clocks go back) resolves to the earlier of the two; a time that never occurs (clocks go
    /// forward) is shifted forward by the length of the gap. Facility staff type local times, and
    /// refusing an ambiguous 01:30 would stop a facility posting a night shift on the night the clocks change.
    /// </summary>
    public static Instant ToInstant(LocalDateTime local, DateTimeZone zone)
        => zone.ResolveLocal(local, Resolvers.LenientResolver).ToInstant();

    public static LocalDateTime ToLocal(Instant instant, DateTimeZone zone)
        => instant.InZone(zone).LocalDateTime;

    public static Instant FromUtc(DateTime utc)
        => Instant.FromDateTimeUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc));

    /// <summary>
    /// Paid minutes of a shift: elapsed time on the timeline minus the unpaid break. Elapsed, not the
    /// wall-clock difference, so a daylight-saving night is 11 or 13 hours, not 12.
    /// </summary>
    public static int PaidMinutes(Instant start, Instant end, int unpaidBreakMinutes)
        => (int)(end - start).TotalMinutes - unpaidBreakMinutes;

    public static int PaidMinutes(DateTime startUtc, DateTime endUtc, int unpaidBreakMinutes)
        => PaidMinutes(FromUtc(startUtc), FromUtc(endUtc), unpaidBreakMinutes);
}
