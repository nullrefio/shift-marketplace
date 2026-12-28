using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.RateCard.Utilities;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.RateCard.Models;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.RateCard.Services;

public interface IRateCardService
{
    [QueryMethod]
    Task<List<RateCardModel>> List(Guid facilityId);
    [CommandMethod]
    Task<RateCardModel> Create(Guid facilityId, SaveRateCardModel model);
    [CommandMethod]
    Task<RateCardModel> Update(Guid facilityId, Guid rateCardId, SaveRateCardModel model);
}

/// <summary>
/// Rate cards: bill and pay rate per facility x discipline x shift type with effective dates; shift defaults come from here (decision D8).
/// Two cards for the same combination cannot overlap in dates.
/// </summary>
[ScopedLifetime]
public class RateCardService : ServiceBase, IRateCardService
{
    public RateCardService(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<List<RateCardModel>> List(Guid facilityId)
    {
        var caller = await GetCaller();
        await GetVisibleFacility(facilityId);
        var seesPay = RolePermissions.Has(caller.Role, PermissionConstants.PayRateView);
        var seesBill = RolePermissions.Has(caller.Role, PermissionConstants.BillRateView);
        if (!seesPay && !seesBill)
            throw new ForbiddenException();

        var items = await _context.RateCard
            .AsNoTracking()
            .Where(x => x.FacilityId == facilityId)
            .OrderBy(x => x.Discipline).ThenBy(x => x.ShiftType).ThenByDescending(x => x.EffectiveFrom)
            .ToListAsync();
        return items.Select(x => x.ToModel(seesBill, seesPay)).ToList();
    }

    public async Task<RateCardModel> Create(Guid facilityId, SaveRateCardModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.RateCardManage);
        await _context.Facility.AsNoTracking().FirstOrDefaultAsync(x => x.Id == facilityId).ThrowIfNotFoundAsync(nameof(_context.Facility));
        await EnsureNoOverlap(facilityId, model, null);

        var entity = new DbEntity.RateCard { FacilityId = facilityId };
        Apply(entity, model);
        _context.AddItem(entity);
        await _context.SaveChangesAsync();
        return entity.ToModel(true, true);
    }

    public async Task<RateCardModel> Update(Guid facilityId, Guid rateCardId, SaveRateCardModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.RateCardManage);

        var entity = await _context.RateCard
            .FirstOrDefaultAsync(x => x.Id == rateCardId && x.FacilityId == facilityId)
            .ThrowIfNotFoundAsync(nameof(_context.RateCard));
        await EnsureNoOverlap(facilityId, model, rateCardId);

        // Shifts already posted keep the rates they were given; only new shifts see the new card.
        Apply(entity, model);
        await _context.SaveChangesAsync();
        return entity.ToModel(true, true);
    }

    private async Task EnsureNoOverlap(Guid facilityId, SaveRateCardModel model, Guid? ignoreId)
    {
        var from = model.EffectiveFrom.ToDateOnly();
        var to = model.EffectiveTo?.ToDateOnly();

        await _context.RateCard.AnyAsync(x =>
            x.FacilityId == facilityId && x.Discipline == model.Discipline && x.ShiftType == model.ShiftType
            && x.Id != ignoreId
            && (to == null || x.EffectiveFrom <= to)
            && (x.EffectiveTo == null || x.EffectiveTo >= from))
            .ThrowIfExistsAsync(nameof(_context.RateCard));
    }

    private static void Apply(DbEntity.RateCard entity, SaveRateCardModel model)
    {
        entity.Discipline = model.Discipline;
        entity.ShiftType = model.ShiftType;
        entity.BillRate = model.BillRate;
        entity.PayRate = model.PayRate;
        entity.EffectiveFrom = model.EffectiveFrom.ToDateOnly();
        entity.EffectiveTo = model.EffectiveTo?.ToDateOnly();
    }

}
