using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Utilities;

public static class Extensions
{
    public static SignOffItemModel ToModel(this DbEntity.Booking x)
    {
        var shift = x.Shift;
        var zone = DateTimeZoneProviders.Tzdb[shift.TimeZoneId];
        LocalDateTime Local(DateTime utc) => FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(utc), zone);
        LocalDateTime? LocalOrNull(DateTime? utc) => utc is null ? null : Local(utc.Value);

        decimal? clocked = x.CheckInTimestamp is null || x.CheckOutTimestamp is null
            ? null
            : SignOffRules.BilledHours(x.CheckInTimestamp.Value, x.CheckOutTimestamp.Value, null, null, shift.UnpaidBreakMinutes);
        return new SignOffItemModel
        {
            BookingId = x.Id,
            FacilityId = shift.FacilityId,
            FacilityName = shift.Facility.Name,
            UnitName = shift.FacilityUnit.Name,
            ClinicianName = $"{x.Clinician.FirstName} {x.Clinician.LastName}",
            Discipline = shift.Discipline,
            TimeZoneId = shift.TimeZoneId,
            Start = Local(shift.StartTimestamp),
            End = Local(shift.EndTimestamp),
            CheckIn = LocalOrNull(x.CheckInTimestamp),
            CheckOut = LocalOrNull(x.CheckOutTimestamp),
            UnpaidBreakMinutes = shift.UnpaidBreakMinutes,
            ScheduledHours = Math.Round(SignOffRules.BilledHours(shift.StartTimestamp, shift.EndTimestamp, null, null, shift.UnpaidBreakMinutes), 2),
            ClockedHours = clocked is null ? null : Math.Round(clocked.Value, 2),
            BilledHours = Math.Round(SignOffRules.BilledHours(shift.StartTimestamp, shift.EndTimestamp, x.AdjustedStartTimestamp, x.AdjustedEndTimestamp, shift.UnpaidBreakMinutes), 2),
            CheckInDistanceMeters = x.CheckInDistanceMeters,
            CheckOutDistanceMeters = x.CheckOutDistanceMeters,
            OutsideGeofence = x.OutsideGeofence,
            AutoSignOn = x.SignedOffTimestamp is null && x.CheckOutTimestamp is not null ? Local(SignOffRules.AutoSignDue(x.CheckOutTimestamp.Value)) : null,
            IsSignedOff = x.SignedOffTimestamp is not null,
            SignedOffAutomatically = x.SignedOffAutomatically,
            AdjustedStart = LocalOrNull(x.AdjustedStartTimestamp),
            AdjustedEnd = LocalOrNull(x.AdjustedEndTimestamp),
            SignOffNote = x.SignOffNote,
        };
    }
}
