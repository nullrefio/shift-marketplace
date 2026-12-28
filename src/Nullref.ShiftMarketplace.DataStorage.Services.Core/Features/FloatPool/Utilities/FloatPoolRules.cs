namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Utilities;

/// <summary>Who counts as in a facility's float pool on a day, and for which unit. Pure, so offering, booking and the page agree.</summary>
public static class FloatPoolRules
{
    public static bool IsActive(DbEntity.FloatPoolMember member, DateOnly today)
        => member.ActiveFrom <= today && (member.ActiveTo is null || member.ActiveTo >= today);

    /// <summary>A member with no home units works any unit; otherwise the shift's unit must be one of theirs.</summary>
    public static bool CoversUnit(DbEntity.FloatPoolMember member, Guid unitId)
        => member.HomeUnitIds.Count == 0 || member.HomeUnitIds.Contains(unitId);

    public static DateOnly Today(DateTime utcNow) => DateOnly.FromDateTime(utcNow);
}
