using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Utilities;

public static class Extensions
{
    public static BookingModel ToModel(this DbEntity.Booking item, DbEntity.AppUser caller)
    {
        var shift = item.Shift;
        var zone = DateTimeZoneProviders.Tzdb[shift.TimeZoneId];
        LocalDateTime? Local(DateTime? utc) => utc is null ? null : FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(utc.Value), zone);

        return new BookingModel
        {
            BookingId = item.Id,
            ShiftId = item.ShiftId,
            ClinicianId = item.ClinicianId,
            ClinicianName = $"{item.Clinician.FirstName} {item.Clinician.LastName}",
            Status = item.Status,
            FacilityName = shift.Facility.Name,
            UnitName = shift.FacilityUnit.Name,
            Discipline = shift.Discipline,
            Start = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.StartTimestamp), zone),
            End = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.EndTimestamp), zone),
            TimeZoneId = shift.TimeZoneId,
            PayRate = caller.SeesPayRate() ? shift.PayRate : null,
            BillRate = caller.SeesBillRate() ? shift.BillRate : null,
            IncentiveAmount = shift.IncentiveAmount,
            CheckIn = Local(item.CheckInTimestamp),
            CheckOut = Local(item.CheckOutTimestamp),
            CancellationFeeAmount = caller.Role == UserRoleConstants.Clinician ? null : item.CancellationFeeAmount,
            CancellationReason = item.CancellationReason,
            FacilityId = shift.FacilityId,
            ArrivalInstructions = shift.FacilityUnit.ArrivalInstructions,
            ParkingNotes = shift.FacilityUnit.ParkingNotes,
            ReportToName = shift.FacilityUnit.ReportToName,
            ReportToPhone = shift.FacilityUnit.ReportToPhone,
            OrientationNote = shift.Facility.OrientationNote,
            FacilityLatitude = shift.Facility.Latitude,
            FacilityLongitude = shift.Facility.Longitude,
            GeofenceRadiusMeters = shift.Facility.GeofenceRadiusMeters,
            CheckInDistanceMeters = item.CheckInDistanceMeters,
            CheckOutDistanceMeters = item.CheckOutDistanceMeters,
            OutsideGeofence = item.OutsideGeofence,
            IsSignedOff = item.SignedOffTimestamp is not null,
            AdjustedStart = Local(item.AdjustedStartTimestamp),
            AdjustedEnd = Local(item.AdjustedEndTimestamp),
            SignOffNote = item.SignOffNote,
        };
    }
}
