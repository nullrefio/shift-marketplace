using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Services;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>How far from the facility a clinician checks in, and the facility's sign-off of the hours worked.</summary>
public class SignOffTests : IDisposable
{
    // The scenario facility is at 32.78, -96.80. 0.0009 degrees of latitude is about 100 m; 0.2 degrees about 22 km.
    private static readonly SaveCheckPointModel Near = new() { Latitude = 32.7809, Longitude = -96.80 };
    private static readonly SaveCheckPointModel Far = new() { Latitude = 32.98, Longitude = -96.80 };

    private readonly Scenario _s = new();

    public SignOffTests()
    {
        _s.H.Clock.Set(new DateTime(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc));
    }

    public void Dispose() => _s.Dispose();

    private IBookingService Bookings => _s.H.Get<IBookingService>();
    private ISignOffService SignOffs => _s.H.Get<ISignOffService>();

    private async Task<(BookingModel Booking, DateTime Start)> Book()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);
        var booking = await Bookings.Claim(shiftId);
        return (booking, await _s.StartOf(shiftId));
    }

    /// <summary>Works the whole shift and leaves the hours waiting for sign-off.</summary>
    private async Task<(BookingModel Booking, DateTime Start)> Work()
    {
        var (booking, start) = await Book();
        _s.H.Clock.Set(start.AddMinutes(-5));
        await Bookings.CheckIn(booking.BookingId, Near);
        _s.H.Clock.Set(start.AddHours(12).AddMinutes(10));
        await Bookings.CheckOut(booking.BookingId, Near);
        return (booking, start);
    }

    [Fact]
    public void TheDistance_UsesTheSharedHelper_AndNeverGuessesAZero()
    {
        // One degree of latitude is about 111.2 km.
        Assert.InRange(Geofence.DistanceMeters(33.0, -96.8, 32.0, -96.8)!.Value, 111_000, 111_400);
        Assert.Equal(0, Geofence.DistanceMeters(32.78, -96.80, 32.78, -96.80));
        Assert.Null(Geofence.DistanceMeters(null, null, 32.78, -96.80));
        Assert.Null(Geofence.DistanceMeters(32.78, -96.80, null, null));
    }

    [Theory]
    [InlineData(400, 400, false)]
    [InlineData(401, 400, true)]
    [InlineData(5000, 5000, false)]
    public void ARadius_IsInclusive(int distance, int radius, bool outside) => Assert.Equal(outside, Geofence.IsOutside(distance, radius));

    [Fact]
    public void NoReading_IsNeverOutside() => Assert.False(Geofence.IsOutside(null, 400));

    [Theory]
    [InlineData(300, "1000 ft")]
    [InlineData(1930, "1.2 mi")]
    public void TheDistance_IsWrittenInMilesOrFeet(int meters, string expected) => Assert.Equal(expected, Geofence.Describe(meters));

    [Fact]
    public async Task CheckIn_NearTheFacility_StoresTheReading_AndDoesNotFlagIt()
    {
        var (booking, start) = await Book();
        _s.H.Clock.Set(start.AddMinutes(-5));
        var done = await Bookings.CheckIn(booking.BookingId, Near);

        Assert.InRange(done.CheckInDistanceMeters!.Value, 90, 110);
        Assert.False(done.OutsideGeofence);
        var row = await _s.Context.Booking.AsNoTracking().SingleAsync();
        Assert.Equal(Near.Latitude, row.CheckInLatitude);
    }

    [Fact]
    public async Task CheckIn_OutsideTheRadius_AsksFirst_ThenFlagsIt()
    {
        var (booking, start) = await Book();
        _s.H.Clock.Set(start.AddMinutes(-5));

        var refused = await Assert.ThrowsAsync<RequestValidationException>(() => Bookings.CheckIn(booking.BookingId, Far));
        Assert.Contains("from General Hospital. Check in anyway?", System.Text.Json.JsonSerializer.Serialize(refused.Errors));
        Assert.Equal(BookingStatusConstants.Confirmed, (await _s.Context.Booking.AsNoTracking().SingleAsync()).Status);

        var done = await Bookings.CheckIn(booking.BookingId, new SaveCheckPointModel { Latitude = Far.Latitude, Longitude = Far.Longitude, AcceptOutside = true });
        Assert.True(done.OutsideGeofence);
        Assert.InRange(done.CheckInDistanceMeters!.Value, 20_000, 24_000);
        Assert.Equal(BookingStatusConstants.CheckedIn, done.Status);
    }

    [Fact]
    public async Task CheckIn_WithoutALocation_StillWorks_AndShowsNoDistance()
    {
        var (booking, start) = await Book();
        _s.H.Clock.Set(start.AddMinutes(-5));
        var done = await Bookings.CheckIn(booking.BookingId, new SaveCheckPointModel());

        Assert.Null(done.CheckInDistanceMeters);
        Assert.False(done.OutsideGeofence);
    }

    [Fact]
    public async Task TheFacilitysRadius_DecidesWhatIsOutside()
    {
        (await _s.Context.Facility.FirstAsync()).GeofenceRadiusMeters = 150;
        await _s.Context.SaveChangesAsync();
        var (booking, start) = await Book();
        _s.H.Clock.Set(start.AddMinutes(-5));

        // About 100 m is inside 150 m but 250 m is not.
        Assert.False((await Bookings.CheckIn(booking.BookingId, Near)).OutsideGeofence);
        _s.H.Clock.Set(start.AddHours(12));
        await Assert.ThrowsAsync<RequestValidationException>(() => Bookings.CheckOut(booking.BookingId, new SaveCheckPointModel { Latitude = 32.7823, Longitude = -96.80 }));
    }

    [Fact]
    public async Task CheckOut_TellsTheFacility_AndHoldsTheTimesheetUntilSignOff()
    {
        var (booking, _) = await Work();

        var told = await _s.Context.NotificationLog.AsNoTracking().Where(x => x.Kind == NotificationKindConstants.SignOffNeeded).ToListAsync();
        Assert.Contains(told, x => x.RecipientUserId == _s.FacilityManager.Id);
        Assert.Empty(await _s.Context.TimesheetPush.ToListAsync());
        Assert.Equal(0, await _s.H.Get<ITimesheetPushService>().ProcessPending());

        _s.As(_s.FacilityManager);
        var waiting = await SignOffs.List(false);
        Assert.Equal(booking.BookingId, waiting.Single().BookingId);

        var signed = await SignOffs.Approve(booking.BookingId, new SaveSignOffModel());
        Assert.True(signed.IsSignedOff);
        Assert.Empty(await SignOffs.List(false));
        Assert.Single(await SignOffs.List(true));
    }

    [Fact]
    public async Task AdjustedHours_ChangeTheRevenue_TheTimesheetAndTheCliniciansView()
    {
        var (booking, start) = await Work();
        var analytics = _s.H.Get<IAnalyticsService>();
        var period = new AnalyticsFilterModel { From = new LocalDate(2026, 10, 1), To = new LocalDate(2026, 10, 31) };
        _s.As(_s.Admin);
        Assert.Equal(1140m, (await analytics.GetFinancials(period)).Totals.Revenue);   // 12 hours at 95

        var zone = DateTimeZoneProviders.Tzdb["America/Chicago"];
        var shiftStart = Instant.FromDateTimeUtc(DateTime.SpecifyKind(start, DateTimeKind.Utc)).InZone(zone).LocalDateTime;
        _s.As(_s.FacilityManager);
        var signed = await SignOffs.Approve(booking.BookingId, new SaveSignOffModel { Start = shiftStart.PlusHours(1), End = shiftStart.PlusHours(11), Note = "Sent home early, census was low" });

        Assert.Equal(10m, signed.BilledHours);
        Assert.Equal(12m, signed.ScheduledHours);
        _s.As(_s.Admin);
        Assert.Equal(950m, (await analytics.GetFinancials(period)).Totals.Revenue);     // 10 hours at 95

        _s.As(_s.NurseUser);
        var mine = (await Bookings.ListOwn(new BookingFilterModel { PageSize = 10 })).Items.Single();
        Assert.Equal("Sent home early, census was low", mine.SignOffNote);
        Assert.Equal(shiftStart.PlusHours(1), mine.AdjustedStart);

        await _s.H.Get<ITimesheetPushService>().ProcessPending();
        var push = await _s.Context.TimesheetPush.AsNoTracking().SingleAsync();
        Assert.Equal(TimesheetPushStatusConstants.Sent, push.Status);
    }

    [Fact]
    public async Task TimesThatMatchTheShift_AreNotAnAdjustment()
    {
        var (booking, start) = await Work();
        var zone = DateTimeZoneProviders.Tzdb["America/Chicago"];
        var shiftStart = Instant.FromDateTimeUtc(DateTime.SpecifyKind(start, DateTimeKind.Utc)).InZone(zone).LocalDateTime;
        _s.As(_s.FacilityManager);
        var signed = await SignOffs.Approve(booking.BookingId, new SaveSignOffModel { Start = shiftStart, End = shiftStart.PlusHours(12), Note = "As scheduled" });

        Assert.Null(signed.AdjustedStart);
        Assert.Null(signed.SignOffNote);
    }

    [Fact]
    public async Task AnAdjustment_NeedsANote_ASaneRange_AndStaysNearTheShift()
    {
        var (booking, start) = await Work();
        var zone = DateTimeZoneProviders.Tzdb["America/Chicago"];
        var shiftStart = Instant.FromDateTimeUtc(DateTime.SpecifyKind(start, DateTimeKind.Utc)).InZone(zone).LocalDateTime;
        _s.As(_s.FacilityManager);

        await Assert.ThrowsAsync<RequestValidationException>(() => SignOffs.Approve(booking.BookingId, new SaveSignOffModel { Start = shiftStart, End = shiftStart.PlusHours(10) }));
        await Assert.ThrowsAsync<RequestValidationException>(() => SignOffs.Approve(booking.BookingId, new SaveSignOffModel { Start = shiftStart.PlusHours(5), End = shiftStart.PlusHours(4), Note = "x" }));
        await Assert.ThrowsAsync<RequestValidationException>(() => SignOffs.Approve(booking.BookingId, new SaveSignOffModel { Start = shiftStart.PlusHours(-20), End = shiftStart.PlusHours(10), Note = "Far too early" }));
        Assert.Empty(await _s.Context.TimesheetPush.ToListAsync());
    }

    [Fact]
    public async Task OnlyFacilityStaffWithPostRights_CanSignOff_AndOnlyOnce()
    {
        var (booking, _) = await Work();

        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => SignOffs.Approve(booking.BookingId, new SaveSignOffModel()));

        var viewer = new AppUser { Email = $"viewer-{Guid.NewGuid():N}@example.com", DisplayName = "Viewer", Role = UserRoleConstants.Viewer, PasswordHash = PasswordHasher.Hash("x") };
        _s.Context.AppUser.Add(viewer);
        await _s.Context.SaveChangesAsync();
        _s.As(viewer);
        Assert.Single(await SignOffs.List(false));
        await Assert.ThrowsAsync<ForbiddenException>(() => SignOffs.Approve(booking.BookingId, new SaveSignOffModel()));

        _s.As(_s.FacilityManager);
        await SignOffs.Approve(booking.BookingId, new SaveSignOffModel());
        await Assert.ThrowsAsync<EntityExistsException>(() => SignOffs.Approve(booking.BookingId, new SaveSignOffModel()));
    }

    [Fact]
    public async Task AManagerAtAnotherFacility_NeitherSeesNorSignsOff()
    {
        var (booking, _) = await Work();
        var other = new Facility { Name = "Other Hospital", TimeZoneId = "America/Chicago", State = "TX", Latitude = 32.9, Longitude = -96.9 };
        var manager = new AppUser { Email = $"other-{Guid.NewGuid():N}@example.com", DisplayName = "Other", Role = UserRoleConstants.FacilityManager, PasswordHash = PasswordHasher.Hash("x") };
        _s.Context.Facility.Add(other);
        _s.Context.AppUser.Add(manager);
        _s.Context.FacilityUser.Add(new FacilityUser { AppUserId = manager.Id, FacilityId = other.Id });
        await _s.Context.SaveChangesAsync();

        _s.As(manager);
        Assert.Empty(await SignOffs.List(false));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => SignOffs.Approve(booking.BookingId, new SaveSignOffModel()));
    }

    [Fact]
    public async Task ABookingThatWasNotWorked_CannotBeSignedOff()
    {
        var (booking, _) = await Book();
        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<RequestValidationException>(() => SignOffs.Approve(booking.BookingId, new SaveSignOffModel()));
    }

    [Fact]
    public async Task After48Hours_TheHoursAreSignedOffAsScheduled_WithAnAuditEvent()
    {
        var (booking, start) = await Work();
        var checkedOut = start.AddHours(12).AddMinutes(10);
        var closer = _s.H.Get<ISignOffCloser>();

        _s.H.Clock.Set(checkedOut.AddHours(47));
        Assert.Equal(0, await closer.AutoSign());
        Assert.Empty(await _s.Context.TimesheetPush.ToListAsync());

        _s.H.Clock.Set(checkedOut.AddHours(49));
        Assert.Equal(1, await closer.AutoSign());
        var row = await _s.Context.Booking.AsNoTracking().SingleAsync();
        Assert.NotNull(row.SignedOffTimestamp);
        Assert.True(row.SignedOffAutomatically);
        Assert.Null(row.SignedOffByUserId);
        Assert.Null(row.AdjustedStartTimestamp);
        Assert.Equal(TimesheetPushStatusConstants.Pending, (await _s.Context.TimesheetPush.SingleAsync()).Status);

        var audit = await _s.Context.AuditEvent.AsNoTracking().SingleAsync(x => x.Action == "AutoSignOffBooking");
        Assert.Equal(booking.BookingId, audit.EntityId);
        Assert.Equal(_s.Facility.Id, audit.FacilityId);

        Assert.Equal(0, await closer.AutoSign());
        Assert.Single(await _s.Context.TimesheetPush.ToListAsync());
    }

    [Fact]
    public async Task ASignedOffBooking_IsNotSignedOffAgainBySweep()
    {
        var (booking, start) = await Work();
        _s.As(_s.FacilityManager);
        await SignOffs.Approve(booking.BookingId, new SaveSignOffModel());

        _s.H.Clock.Set(start.AddDays(5));
        Assert.Equal(0, await _s.H.Get<ISignOffCloser>().AutoSign());
        Assert.False((await _s.Context.Booking.AsNoTracking().SingleAsync()).SignedOffAutomatically);
        Assert.Single(await _s.Context.TimesheetPush.ToListAsync());
    }
}
