using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Report.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Report.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Paging.Models;
using Nullref.Common.ModelBases.Exceptions;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Lists page and sort through the pipeline instead of capping silently.</summary>
public class PagingTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private IShiftService Shifts => _s.H.Get<IShiftService>();

    private async Task AddShifts(int count, DateTime firstStartUtc, ShiftStatusConstants status = ShiftStatusConstants.Open)
    {
        for (var i = 0; i < count; i++)
        {
            var start = firstStartUtc.AddHours(i * 13);
            _s.Context.Shift.Add(new Shift
            {
                FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse,
                StartTimestamp = start, EndTimestamp = start.AddHours(12), TimeZoneId = _s.Facility.TimeZoneId, ShiftType = ShiftTypeConstants.Day,
                BillRate = 95m, PayRate = 62m, Status = status,
            });
        }

        await _s.Context.SaveChangesAsync();
    }

    [Fact]
    public async Task List_PagesSixHundredFiftyShifts_NewestFirst_WithoutASilentCap()
    {
        await AddShifts(650, new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));

        _s.As(_s.Admin);
        var page1 = await Shifts.List(new ShiftFilterModel { PageSize = 100 });

        Assert.Equal(650, page1.TotalItems);
        Assert.Equal(7, page1.TotalPages);
        Assert.Equal(100, page1.Items.Count);
        Assert.Equal(page1.Items.OrderByDescending(x => x.Start).Select(x => x.ShiftId), page1.Items.Select(x => x.ShiftId));

        var newest = await _s.Context.Shift.AsNoTracking().MaxAsync(x => x.StartTimestamp);
        Assert.Equal(newest, await _s.StartOf(page1.Items[0].ShiftId));

        var last = await Shifts.List(new ShiftFilterModel { PageSize = 100, PageNumber = 7 });
        Assert.Equal(50, last.Items.Count);
        Assert.True(last.IsLastPage);
    }

    [Fact]
    public async Task List_ASortOnAnotherColumnIsAccepted_AndAnUnknownOneIsRejected()
    {
        await AddShifts(3, new DateTime(2026, 11, 2, 12, 0, 0, DateTimeKind.Utc));

        _s.As(_s.Admin);
        var byStartAscending = await Shifts.List(new ShiftFilterModel { Order = "start,asc" });
        Assert.Equal(byStartAscending.Items.OrderBy(x => x.Start).Select(x => x.ShiftId), byStartAscending.Items.Select(x => x.ShiftId));

        await Assert.ThrowsAnyAsync<Exception>(() => Shifts.List(new ShiftFilterModel { Order = "payRate,asc" }));
    }

    [Fact]
    public async Task List_FromAndTo_AreFacilityLocalDates_NotAWiderUtcWindow()
    {
        // Chicago is UTC-5 on 2026-10-20. Local 20th = 05:00 UTC on the 20th up to 05:00 UTC on the 21st.
        var inside = new[] { new DateTime(2026, 10, 20, 5, 0, 0, DateTimeKind.Utc), new DateTime(2026, 10, 21, 4, 59, 0, DateTimeKind.Utc) };
        var outside = new[] { new DateTime(2026, 10, 20, 4, 59, 0, DateTimeKind.Utc), new DateTime(2026, 10, 21, 5, 0, 0, DateTimeKind.Utc) };
        foreach (var start in inside.Concat(outside))
            await AddShifts(1, start);

        _s.As(_s.Admin);
        var page = await Shifts.List(new ShiftFilterModel { From = new LocalDate(2026, 10, 20), To = new LocalDate(2026, 10, 20) });

        Assert.Equal(2, page.TotalItems);
        var starts = new List<DateTime>();
        foreach (var item in page.Items)
            starts.Add(await _s.StartOf(item.ShiftId));
        Assert.Equal(inside.OrderByDescending(x => x), starts);
    }

    [Fact]
    public async Task List_FromAndTo_HonourADaylightSavingDay()
    {
        // 2026-11-01 is 25 hours long in Chicago: local midnight is 05:00 UTC, the next local midnight is 06:00 UTC on the 2nd.
        await AddShifts(1, new DateTime(2026, 11, 2, 5, 30, 0, DateTimeKind.Utc));   // 23:30 CST on the 1st
        await AddShifts(1, new DateTime(2026, 11, 2, 6, 0, 0, DateTimeKind.Utc));    // 00:00 CST on the 2nd

        _s.As(_s.Admin);
        var page = await Shifts.List(new ShiftFilterModel { From = new LocalDate(2026, 11, 1), To = new LocalDate(2026, 11, 1) });

        Assert.Equal(1, page.TotalItems);
    }

    [Fact]
    public async Task List_AFacilityUserStillSeesOnlyTheirFacility_AndAPageSizeAboveTheLimitIsRejected()
    {
        await AddShifts(2, new DateTime(2026, 11, 2, 12, 0, 0, DateTimeKind.Utc));
        var other = new Facility { Name = "Other Hospital", TimeZoneId = "America/Chicago", State = "TX" };
        _s.Context.Facility.Add(other);
        var otherUnit = new FacilityUnit { FacilityId = other.Id, Name = "ER", UnitType = UnitTypeConstants.Er };
        _s.Context.FacilityUnit.Add(otherUnit);
        _s.Context.Shift.Add(new Shift
        {
            FacilityId = other.Id, FacilityUnitId = otherUnit.Id, Discipline = DisciplineConstants.RegisteredNurse,
            StartTimestamp = new DateTime(2026, 11, 3, 12, 0, 0, DateTimeKind.Utc), EndTimestamp = new DateTime(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc),
            TimeZoneId = other.TimeZoneId, ShiftType = ShiftTypeConstants.Day, BillRate = 90m, PayRate = 60m, Status = ShiftStatusConstants.Open,
        });
        await _s.Context.SaveChangesAsync();

        _s.As(_s.FacilityManager);
        var page = await Shifts.List(new ShiftFilterModel());
        Assert.Equal(2, page.TotalItems);
        Assert.All(page.Items, x => Assert.Equal(_s.Facility.Id, x.FacilityId));
        Assert.All(page.Items, x => Assert.Null(x.PayRate));

        await Assert.ThrowsAsync<RequestValidationException>(() => Shifts.List(new ShiftFilterModel { PageSize = ListFilterModel.MaxPageSize + 1 }));
    }

    [Fact]
    public async Task ListOwn_PagesTheClinicians_OwnBookings_NewestFirst()
    {
        foreach (var day in new[] { 20, 21, 22 })
        {
            var id = await _s.PostShift(new LocalDateTime(2026, 10, day, 7, 0), new LocalDateTime(2026, 10, day, 19, 0), ClaimModeConstants.InstantBook);
            _s.As(_s.NurseUser);
            await _s.H.Get<IBookingService>().Claim(id);
        }

        var first = await _s.H.Get<IBookingService>().ListOwn(new BookingFilterModel { PageSize = 2 });
        Assert.Equal(3, first.TotalItems);
        Assert.Equal(2, first.Items.Count);
        Assert.Equal(22, first.Items[0].Start.Day);

        var second = await _s.H.Get<IBookingService>().ListOwn(new BookingFilterModel { PageSize = 2, PageNumber = 2 });
        Assert.Equal([20], second.Items.Select(x => x.Start.Day));
    }

    [Fact]
    public async Task ListNotifications_Pages_AndFiltersByShift()
    {
        var shiftId = await _s.PostShift();
        for (var i = 0; i < 30; i++)
            _s.Context.NotificationLog.Add(new NotificationLog
            {
                ClinicianId = _s.Nurse.Id, ShiftId = shiftId, Kind = NotificationKindConstants.ShiftOffered, Channel = NotificationChannelConstants.Push,
                Status = NotificationStatusConstants.Skipped, SentTimestamp = new DateTime(2026, 10, 14, 12, 0, 0, DateTimeKind.Utc).AddMinutes(i),
            });
        await _s.Context.SaveChangesAsync();

        _s.As(_s.Admin);
        var page = await _s.H.Get<IReportService>().ListNotifications(new NotificationLogFilterModel { ShiftId = shiftId, PageSize = 10, PageNumber = 2 });
        Assert.True(page.TotalItems >= 30);
        Assert.Equal(10, page.Items.Count);
        Assert.Equal(page.Items.OrderByDescending(x => x.SentUtc).Select(x => x.NotificationLogId), page.Items.Select(x => x.NotificationLogId));
    }
}
