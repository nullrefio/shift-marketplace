using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Utilities;

public static class Extensions
{
    public static ConsentEventModel ToModel(this DbEntity.ContactConsent x) => new()
    {
        Id = x.Id,
        Granted = x.Granted,
        DisclosureVersion = x.DisclosureVersion,
        Phone = x.Phone,
        Source = x.Source,
        RecordedTimestamp = DateTime.SpecifyKind(x.RecordedTimestamp, DateTimeKind.Utc),
    };
}
