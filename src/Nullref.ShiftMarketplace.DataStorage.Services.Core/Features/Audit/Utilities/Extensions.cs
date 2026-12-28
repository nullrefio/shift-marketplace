using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Utilities;

public static class Extensions
{
    /// <summary>The actor's display name is not set here; the service names the whole page in one query.</summary>
    public static AuditEventModel ToListModel(this DbEntity.AuditEvent x) => new()
    {
        AuditEventId = x.Id,
        OccurredUtc = LocalDateTime.FromDateTime(DateTime.SpecifyKind(x.OccurredTimestamp, DateTimeKind.Unspecified)),
        ActorUserId = x.ActorUserId,
        ActorRole = x.ActorRole,
        Action = x.Action,
        EntityType = x.EntityType,
        EntityId = x.EntityId,
        FacilityId = x.FacilityId,
        Summary = x.Summary,
    };
}
