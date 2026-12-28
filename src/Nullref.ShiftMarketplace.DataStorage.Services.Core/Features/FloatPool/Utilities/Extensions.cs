using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Utilities;

public static class Extensions
{
    /// <param name="units">Unit names by id, for the member's home units.</param>
    /// <param name="worked">What each member has worked here as a pool member, by clinician.</param>
    public static FloatPoolMemberModel ToModel(this DbEntity.FloatPoolMember x, DateOnly today, Dictionary<Guid, string> units, Dictionary<Guid, (int Shifts, decimal Hours)> worked) => new()
    {
        ClinicianId = x.ClinicianId,
        Name = $"{x.Clinician.FirstName} {x.Clinician.LastName}",
        Email = x.Clinician.Email,
        Discipline = x.Clinician.Discipline,
        HomeUnitIds = x.HomeUnitIds,
        HomeUnitNames = x.HomeUnitIds.Where(units.ContainsKey).Select(id => units[id]).ToList(),
        ActiveFrom = LocalDate.FromDateOnly(x.ActiveFrom),
        ActiveTo = x.ActiveTo is { } to ? LocalDate.FromDateOnly(to) : null,
        IsActive = FloatPoolRules.IsActive(x, today),
        ShiftsWorked = worked.TryGetValue(x.ClinicianId, out var w) ? w.Shifts : 0,
        HoursWorked = worked.TryGetValue(x.ClinicianId, out var h) ? Math.Round(h.Hours, 2) : 0m,
    };
}
