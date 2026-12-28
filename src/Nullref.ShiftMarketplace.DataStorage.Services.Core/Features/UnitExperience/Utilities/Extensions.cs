using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.UnitExperience.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.UnitExperience.Utilities;

public static class Extensions
{
    public static UnitExperienceModel ToModel(this DbEntity.ClinicianUnitExperience x) => new()
    {
        UnitType = x.UnitType,
        Years = x.Years,
    };
}
