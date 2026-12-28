using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Utilities;

public static class Extensions
{
    public static SwapModel ToModel(this DbEntity.ShiftSwap swap, DbEntity.AppUser caller, Guid? clinicianId, HashSet<Guid> favorites, DateTime now, double? distance)
    {
        var shift = swap.Shift;
        var zone = NodaTime.DateTimeZoneProviders.Tzdb[shift.TimeZoneId];
        // A swap nobody took before the shift began has simply lapsed.
        var status = swap.Status is SwapStatusConstants.Open or SwapStatusConstants.PendingApproval && shift.StartTimestamp <= now ? SwapStatusConstants.Cancelled : swap.Status;
        return new SwapModel
        {
            SwapId = swap.Id, BookingId = swap.BookingId, ShiftId = swap.ShiftId, Status = status,
            FacilityName = shift.Facility.Name, UnitName = shift.FacilityUnit.Name, Discipline = shift.Discipline,
            Start = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.StartTimestamp), zone),
            End = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(shift.EndTimestamp), zone),
            TimeZoneId = shift.TimeZoneId,
            OfferedBy = $"{swap.OfferedByClinician.FirstName} {swap.OfferedByClinician.LastName}",
            Note = swap.Note,
            TakenBy = swap.TakerClinician is null ? null : $"{swap.TakerClinician.FirstName} {swap.TakerClinician.LastName}",
            IncentiveAmount = shift.IncentiveAmount,
            PayRate = caller.SeesPayRate() ? shift.PayRate : null,
            NeedsApproval = shift.Facility.SwapNeedsApproval,
            IsMine = clinicianId is not null && swap.OfferedByClinicianId == clinicianId,
            IsFavoriteFacility = favorites.Contains(shift.FacilityId),
            DistanceMiles = distance,
            OfferedUtc = swap.OfferedTimestamp,
        };
    }
}
