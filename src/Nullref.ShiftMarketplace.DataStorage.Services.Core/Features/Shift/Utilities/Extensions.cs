using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;

public static class Extensions
{
    /// <summary>The one include list for a shift with its facility and unit (every shift read uses this, never its own copy).</summary>
    public static IQueryable<DbEntity.Shift> WithFacilityAndUnit(this IQueryable<DbEntity.Shift> source)
        => source.Include(x => x.Facility).Include(x => x.FacilityUnit);

    /// <summary>Which rates the caller may see: clinicians never see bill rates, facility users never see pay rates.</summary>
    public static ShiftModel ToModel(this DbEntity.Shift item, bool seesBillRate, bool seesPayRate)
    {
        var zone = DateTimeZoneProviders.Tzdb[item.TimeZoneId];
        return new ShiftModel
        {
            ShiftId = item.Id,
            FacilityId = item.FacilityId,
            FacilityName = item.Facility.Name,
            State = item.Facility.State,
            FacilityLatitude = item.Facility.Latitude,
            FacilityLongitude = item.Facility.Longitude,
            FacilityUnitId = item.FacilityUnitId,
            UnitName = item.FacilityUnit.Name,
            UnitType = item.FacilityUnit.UnitType,
            Discipline = item.Discipline,
            Start = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(item.StartTimestamp), zone),
            End = FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(item.EndTimestamp), zone),
            TimeZoneId = item.TimeZoneId,
            ShiftType = item.ShiftType,
            UnpaidBreakMinutes = item.UnpaidBreakMinutes,
            PaidMinutes = FacilityCalendar.PaidMinutes(item.StartTimestamp, item.EndTimestamp, item.UnpaidBreakMinutes),
            RequiredCertifications = [.. item.RequiredCertifications],
            MinimumUnitExperienceYears = item.MinimumUnitExperienceYears,
            BillRate = seesBillRate ? item.BillRate : null,
            PayRate = seesPayRate ? item.PayRate : null,
            IncentiveAmount = item.IncentiveAmount,
            IncentiveNote = item.IncentiveNote,
            ClaimMode = item.ClaimMode,
            Status = item.Status,
            Notes = item.Notes,
        };
    }

    public static bool SeesBillRate(this DbEntity.AppUser caller) => RolePermissions.Has(caller.Role, PermissionConstants.BillRateView);

    public static bool SeesPayRate(this DbEntity.AppUser caller) => RolePermissions.Has(caller.Role, PermissionConstants.PayRateView);

    /// <summary>The shift as the booking and eligibility rules see it. Loads need <see cref="WithFacilityAndUnit"/>.</summary>
    public static ShiftFacts ToFacts(this DbEntity.Shift item) => new(
        item.Id,
        item.FacilityId,
        item.Facility.State,
        item.Facility.Latitude,
        item.Facility.Longitude,
        item.FacilityUnit.UnitType,
        item.Discipline,
        item.StartTimestamp,
        item.EndTimestamp,
        item.TimeZoneId,
        item.RequiredCertifications,
        item.MinimumUnitExperienceYears,
        item.RadiusBoostPercent);

    /// <summary>"Active" booking states: the same three integers the filtered unique index is written against.</summary>
    public static IQueryable<DbEntity.Booking> Active(this IQueryable<DbEntity.Booking> source)
        => source.Where(x => x.Status == BookingStatusConstants.Confirmed || x.Status == BookingStatusConstants.CheckedIn || x.Status == BookingStatusConstants.Completed);
}
