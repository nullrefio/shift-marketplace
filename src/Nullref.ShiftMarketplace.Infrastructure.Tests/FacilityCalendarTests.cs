using NodaTime;

namespace Nullref.ShiftMarketplace.Infrastructure.Tests;

public class FacilityCalendarTests
{
    private static readonly DateTimeZone s_chicago = DateTimeZoneProviders.Tzdb["America/Chicago"];

    [Fact]
    public void OvernightShift_AcrossSpringForward_IsOneHourShorter()
    {
        // Sat 2026-03-07 19:00 to Sun 2026-03-08 07:00 local: clocks go forward at 02:00 on the 8th.
        var start = FacilityCalendar.ToInstant(new LocalDateTime(2026, 3, 7, 19, 0), s_chicago);
        var end = FacilityCalendar.ToInstant(new LocalDateTime(2026, 3, 8, 7, 0), s_chicago);
        Assert.Equal(11 * 60, FacilityCalendar.PaidMinutes(start, end, 0));
    }

    [Fact]
    public void OvernightShift_AcrossFallBack_IsOneHourLonger()
    {
        // Sat 2026-10-31 19:00 to Sun 2026-11-01 07:00 local: clocks go back at 02:00 on the 1st.
        var start = FacilityCalendar.ToInstant(new LocalDateTime(2026, 10, 31, 19, 0), s_chicago);
        var end = FacilityCalendar.ToInstant(new LocalDateTime(2026, 11, 1, 7, 0), s_chicago);
        Assert.Equal(13 * 60, FacilityCalendar.PaidMinutes(start, end, 0));
    }

    [Fact]
    public void PaidMinutes_SubtractsUnpaidBreak()
    {
        var start = FacilityCalendar.ToInstant(new LocalDateTime(2026, 6, 1, 7, 0), s_chicago);
        var end = FacilityCalendar.ToInstant(new LocalDateTime(2026, 6, 1, 19, 0), s_chicago);
        Assert.Equal(12 * 60 - 30, FacilityCalendar.PaidMinutes(start, end, 30));
    }
}
