using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Clinician.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Clinician.Utilities;

public static class Extensions
{
    public static ClinicianModel ToModel(this DbEntity.Clinician item) => new()
    {
        ClinicianId = item.Id,
        AppUserId = item.AppUserId,
        FirstName = item.FirstName,
        LastName = item.LastName,
        Email = item.Email,
        Phone = item.Phone,
        Npi = item.Npi,
        Discipline = item.Discipline,
        WorkerType = item.WorkerType,
        HomePostalCode = item.HomePostalCode,
        HomeState = item.HomeState,
        HomeLatitude = item.HomeLatitude,
        HomeLongitude = item.HomeLongitude,
        TravelRadiusMiles = item.TravelRadiusMiles,
        TimeZoneId = item.TimeZoneId,
        ReliabilityScore = item.ReliabilityScore,
        IsActive = item.IsActive,
        OnboardedUtc = item.OnboardedTimestamp is null ? null : DateTime.SpecifyKind(item.OnboardedTimestamp.Value, DateTimeKind.Utc),
    };

    public static void Apply(this DbEntity.Clinician item, SaveClinicianModel model)
    {
        item.AppUserId = model.AppUserId;
        item.FirstName = model.FirstName;
        item.LastName = model.LastName;
        item.Email = model.Email;
        item.Phone = model.Phone;
        item.Npi = model.Npi;
        item.Discipline = model.Discipline;
        item.WorkerType = model.WorkerType;
        item.HomePostalCode = model.HomePostalCode;
        item.HomeState = model.HomeState?.ToUpperInvariant();
        item.HomeLatitude = model.HomeLatitude;
        item.HomeLongitude = model.HomeLongitude;
        item.TravelRadiusMiles = model.TravelRadiusMiles;
        item.TimeZoneId = model.TimeZoneId;
        item.IsActive = model.IsActive;
    }
}
