using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Availability.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Availability.Utilities;

public static class Extensions
{
    public static AvailabilityModel ToModel(this DbEntity.ClinicianAvailability item, DateTimeZone zone) => new()
    {
        AvailabilityId = item.Id,
        Kind = item.Kind,
        DayOfWeek = item.DayOfWeek,
        StartMinuteOfDay = item.StartMinuteOfDay,
        EndMinuteOfDay = item.EndMinuteOfDay,
        BlackoutStart = item.BlackoutStartTimestamp is null ? null : FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(item.BlackoutStartTimestamp.Value), zone),
        BlackoutEnd = item.BlackoutEndTimestamp is null ? null : FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(item.BlackoutEndTimestamp.Value), zone),
        Note = item.Note,
    };
}
