namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Utilities;

/// <summary>How worked hours are confirmed.</summary>
public static class SignOffRules
{
    /// <summary>After this many hours a worked shift is signed off for the facility, so a busy unit never holds up the clinician's pay.</summary>
    public const int AutoSignAfterHours = 48;

    /// <summary>An adjusted time may be up to this far outside the shift's own start and end.</summary>
    public const int MaxAdjustmentHours = 12;

    /// <summary>A shift's hours in decimal hours, less the unpaid break. The signed-off times when there are some, the shift's own otherwise.</summary>
    public static decimal BilledHours(DateTime shiftStart, DateTime shiftEnd, DateTime? adjustedStart, DateTime? adjustedEnd, int unpaidBreakMinutes)
    {
        var start = adjustedStart ?? shiftStart;
        var end = adjustedEnd ?? shiftEnd;
        return Math.Max(0m, (decimal)(end - start).TotalHours - unpaidBreakMinutes / 60m);
    }

    /// <summary>When a worked shift is signed off by the sweep if nobody has done it.</summary>
    public static DateTime AutoSignDue(DateTime checkOutUtc) => checkOutUtc.AddHours(AutoSignAfterHours);
}
