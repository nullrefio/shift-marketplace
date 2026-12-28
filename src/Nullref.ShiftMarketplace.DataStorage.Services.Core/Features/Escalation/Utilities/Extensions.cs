using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Utilities;

public static class Extensions
{
    public static EscalationStepModel ToModel(this DbEntity.FacilityEscalationStep x) => new()
    {
        Position = x.Position,
        Action = x.Action,
        MinutesAfterPost = x.MinutesAfterPost,
        MinutesBeforeStart = x.MinutesBeforeStart,
        Amount = x.Amount,
    };
}
