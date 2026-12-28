using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Utilities;

public static class Extensions
{
    public static UserModel ToModel(this DbEntity.AppUser item, Guid? facilityId) => new()
    {
        UserId = item.Id,
        Email = item.Email,
        DisplayName = item.DisplayName,
        Role = item.Role,
        IsActive = item.IsActive,
        FacilityId = facilityId,
        LastLoginUtc = item.LastLoginTimestamp is null
            ? null
            : NodaTime.LocalDateTime.FromDateTime(DateTime.SpecifyKind(item.LastLoginTimestamp.Value, DateTimeKind.Unspecified)),
    };
}
