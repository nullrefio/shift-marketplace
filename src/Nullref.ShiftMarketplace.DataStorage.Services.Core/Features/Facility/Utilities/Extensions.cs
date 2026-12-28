using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Utilities;

public static class Extensions
{
    public static FacilityModel ToModel(this DbEntity.Facility item) => new()
    {
        FacilityId = item.Id,
        Name = item.Name,
        TimeZoneId = item.TimeZoneId,
        AddressLine1 = item.AddressLine1,
        City = item.City,
        State = item.State,
        PostalCode = item.PostalCode,
        Latitude = item.Latitude,
        Longitude = item.Longitude,
        ContactEmail = item.ContactEmail,
        ClaimMode = item.ClaimMode,
        ClinicianCancelWindowHours = item.ClinicianCancelWindowHours,
        SwapNeedsApproval = item.SwapNeedsApproval,
        OrientationNote = item.OrientationNote,
        GeofenceRadiusMeters = item.GeofenceRadiusMeters,
        FacilityCancelWindowHours = item.FacilityCancelWindowHours,
        FacilityCancelFeeAmount = item.FacilityCancelFeeAmount,
        LateCheckInGraceMinutes = item.LateCheckInGraceMinutes,
        IsActive = item.IsActive,
    };

    public static void Apply(this DbEntity.Facility item, SaveFacilityModel model)
    {
        item.Name = model.Name;
        item.TimeZoneId = model.TimeZoneId;
        item.AddressLine1 = model.AddressLine1;
        item.City = model.City;
        item.State = model.State.ToUpperInvariant();
        item.PostalCode = model.PostalCode;
        item.Latitude = model.Latitude;
        item.Longitude = model.Longitude;
        item.ContactEmail = model.ContactEmail;
        item.ClaimMode = model.ClaimMode;
        item.ClinicianCancelWindowHours = model.ClinicianCancelWindowHours;
        item.SwapNeedsApproval = model.SwapNeedsApproval;
        item.OrientationNote = string.IsNullOrWhiteSpace(model.OrientationNote) ? null : model.OrientationNote;
        item.GeofenceRadiusMeters = model.GeofenceRadiusMeters;
        item.FacilityCancelWindowHours = model.FacilityCancelWindowHours;
        item.FacilityCancelFeeAmount = model.FacilityCancelFeeAmount;
        item.LateCheckInGraceMinutes = model.LateCheckInGraceMinutes;
        item.IsActive = model.IsActive;
    }

    public static FacilityUnitModel ToModel(this DbEntity.FacilityUnit item) => new()
    {
        FacilityUnitId = item.Id,
        FacilityId = item.FacilityId,
        Name = item.Name,
        UnitType = item.UnitType,
        IsActive = item.IsActive,
        ArrivalInstructions = item.ArrivalInstructions,
        ParkingNotes = item.ParkingNotes,
        ReportToName = item.ReportToName,
        ReportToPhone = item.ReportToPhone,
    };
}
