using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using NodaTime;
using NodaTime.Text;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Utilities;

/// <summary>The words of each notification, in one place. Shift times are shown in the shift's own zone.</summary>
public static class NotificationTemplates
{
    public static string When(DbEntity.Shift shift)
    {
        var zone = DateTimeZoneProviders.Tzdb[shift.TimeZoneId];
        var start = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.StartTimestamp), zone);
        var end = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.EndTimestamp), zone);
        return $"{start.ToString("ddd MMM d, h:mm tt", System.Globalization.CultureInfo.InvariantCulture)} to {end.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture)} ({shift.TimeZoneId})";
    }

    /// <summary>The discipline as people write it: RN, LPN, RT, PT.</summary>
    public static string Discipline(DisciplineConstants discipline) => discipline switch
    {
        DisciplineConstants.RegisteredNurse => "RN",
        DisciplineConstants.LicensedPracticalNurse => "LPN",
        DisciplineConstants.RespiratoryTherapist => "RT",
        DisciplineConstants.PhysicalTherapist => "PT",
        _ => discipline.ToString(),
    };

    /// <summary>"Mon Oct 26 7a-7p": day, date and the two times, short enough for a text message.</summary>
    public static string WhenShort(DbEntity.Shift shift)
    {
        var zone = DateTimeZoneProviders.Tzdb[shift.TimeZoneId];
        var start = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.StartTimestamp), zone);
        var end = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.EndTimestamp), zone);
        return $"{start.ToString("ddd MMM d", System.Globalization.CultureInfo.InvariantCulture)} {Clock(start)}-{Clock(end)}";
    }

    private static string Clock(LocalDateTime time)
    {
        var hour = time.Hour % 12 == 0 ? 12 : time.Hour % 12;
        return $"{hour}{(time.Minute > 0 ? ":" + time.Minute.ToString("00") : string.Empty)}{(time.Hour < 12 ? "a" : "p")}";
    }

    /// <summary>The merge fields every shift message can use (the templates are in <c>Integrations.Notifications</c>).</summary>
    public static IReadOnlyDictionary<string, string> Fields(DbEntity.Shift shift)
        => Fields(shift, shift.Facility?.Name ?? string.Empty, shift.FacilityUnit?.Name ?? string.Empty);

    /// <summary>The same fields with the names given, for a shift whose facility and unit are not loaded on it.</summary>
    public static IReadOnlyDictionary<string, string> Fields(DbEntity.Shift shift, string facilityName, string unitName)
    {
        var hasIncentive = shift.IncentiveAmount > 0;
        var amount = shift.IncentiveAmount % 1 == 0 ? $"${shift.IncentiveAmount:0}" : $"${shift.IncentiveAmount:0.00}";
        return new Dictionary<string, string>
        {
            ["facility"] = facilityName,
            ["unit"] = unitName,
            ["discipline"] = Discipline(shift.Discipline),
            ["when"] = When(shift),
            ["whenShort"] = WhenShort(shift),
            ["incentive"] = hasIncentive ? $"{amount}" + (string.IsNullOrWhiteSpace(shift.IncentiveNote) ? string.Empty : $" ({shift.IncentiveNote})") : string.Empty,
            ["arrival"] = ArrivalDetails.ReportTo(shift.FacilityUnit) is { Length: > 0 } reportTo ? reportTo + " " : string.Empty,
            ["reply"] = shift.ClaimMode == ClaimModeConstants.InstantBook ? "Reply YES to book" : "Reply YES to request",
            ["incentiveText"] = hasIncentive ? $" (+{amount})" : string.Empty,
        };
    }

    public static NotificationRequest ToClinician(NotificationKindConstants kind, DbEntity.Clinician clinician, DbEntity.Shift shift, string subject, string body)
        => new(kind, clinician.Id, clinician.AppUserId, shift.Id, $"{clinician.FirstName} {clinician.LastName}", clinician.Email, subject, body, Fields(shift));

    public static NotificationRequest ToFacility(NotificationKindConstants kind, DbEntity.Facility facility, Guid? recipientUserId, DbEntity.Shift shift, string subject, string body)
        => new(kind, null, recipientUserId, shift.Id, facility.Name, facility.ContactEmail, subject, body, Fields(shift));

    public static NotificationRequest Offer(DbEntity.Clinician clinician, DbEntity.Shift shift)
        => ToClinician(NotificationKindConstants.ShiftOffered, clinician, shift,
            $"New {Discipline(shift.Discipline)} shift at {shift.Facility.Name}",
            $"{shift.Facility.Name}, {shift.FacilityUnit.Name}: {When(shift)}." + (shift.IncentiveAmount > 0 ? $" Incentive: {shift.IncentiveAmount:0.00} ({shift.IncentiveNote})." : string.Empty));

    /// <summary>A colleague's shift, offered like any other, marked as a swap.</summary>
    public static NotificationRequest SwapOffer(DbEntity.Clinician clinician, DbEntity.Shift shift, string offeredBy)
        => ToClinician(NotificationKindConstants.SwapOffered, clinician, shift,
            $"{offeredBy} is offering a {Discipline(shift.Discipline)} shift at {shift.Facility.Name}",
            $"Swap: {offeredBy} cannot work {shift.Facility.Name}, {shift.FacilityUnit.Name}: {When(shift)}." + (shift.IncentiveAmount > 0 ? $" Incentive: {shift.IncentiveAmount:0.00}." : string.Empty) + " Open Shifts for me to take it.");
}
