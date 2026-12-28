using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftMessage.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftMessage.Services;
using Nullref.ShiftMarketplace.Integrations.Notifications.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Arrival details on the unit, the orientation flag, and the thread about a booking.</summary>
public class ShiftDayTests : IDisposable
{
    private readonly Scenario _s = new();

    public ShiftDayTests()
    {
        _s.H.Clock.Set(new DateTime(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc));
        var settings = _s.H.Get<NotificationSettings>();
        settings.EmailEnabled = true;
        settings.SmsEnabled = true;
        _s.Nurse.Phone = "+14695550123";
        _s.Nurse.SmsOptedIn = true;
        _s.Context.SaveChanges();
    }

    public void Dispose() => _s.Dispose();

    private IBookingService Bookings => _s.H.Get<IBookingService>();
    private IShiftMessageService Messages => _s.H.Get<IShiftMessageService>();

    private async Task GiveUnitArrivalDetails()
    {
        var unit = await _s.Context.FacilityUnit.FirstAsync(x => x.Id == _s.Icu.Id);
        unit.ArrivalInstructions = "Use the north entrance and badge in at security";
        unit.ParkingNotes = "Garage B, level 2";
        unit.ReportToName = "Dana Kim";
        unit.ReportToPhone = "(312) 555-0100";
        (await _s.Context.Facility.FirstAsync(x => x.Id == _s.Facility.Id)).OrientationNote = "Your charge nurse walks you through the unit for 20 minutes";
        await _s.Context.SaveChangesAsync();
    }

    private async Task<BookingModel> Book(NodaTime.LocalDateTime? start = null, NodaTime.LocalDateTime? end = null)
    {
        var shiftId = await _s.PostShift(start, end, claimMode: ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);
        return await Bookings.Claim(shiftId);
    }

    [Fact]
    public async Task ABookedShift_CarriesTheUnitsArrivalDetails_AndTheOrientationNoteOnTheFirstShift()
    {
        await GiveUnitArrivalDetails();
        var booking = await Book();

        Assert.Equal("Use the north entrance and badge in at security", booking.ArrivalInstructions);
        Assert.Equal("Garage B, level 2", booking.ParkingNotes);
        Assert.Equal("Dana Kim", booking.ReportToName);
        Assert.Equal("(312) 555-0100", booking.ReportToPhone);
        Assert.True(booking.NeedsOrientation);
        Assert.Equal("Your charge nurse walks you through the unit for 20 minutes", booking.OrientationNote);
    }

    [Fact]
    public async Task TheConfirmation_EmailAndText_SayWhereToGo()
    {
        await GiveUnitArrivalDetails();
        await Book();

        var outbox = await _s.Context.NotificationOutbox.AsNoTracking().Where(x => x.ClinicianId == _s.Nurse.Id && x.Kind == NotificationKindConstants.ClaimConfirmed).ToListAsync();
        var email = outbox.Single(x => x.Channel == NotificationChannelConstants.Email);
        Assert.Contains("Arrival: Use the north entrance", email.BodyText);
        Assert.Contains("Parking: Garage B, level 2", email.BodyText);
        Assert.Contains("Ask for Dana Kim, (312) 555-0100.", email.BodyText);
        Assert.Contains("First time here: Your charge nurse", email.BodyText);
        Assert.Contains("Ask for Dana Kim", outbox.Single(x => x.Channel == NotificationChannelConstants.Sms).BodyText);
    }

    [Fact]
    public async Task TheOrientationFlag_ClearsAfterTheFirstCompletedShift()
    {
        await GiveUnitArrivalDetails();
        var first = await Book();
        var second = await Book(new NodaTime.LocalDateTime(2026, 10, 22, 7, 0), new NodaTime.LocalDateTime(2026, 10, 22, 19, 0));
        Assert.True(second.NeedsOrientation);

        var start = await _s.StartOf(first.ShiftId);
        _s.H.Clock.Set(start.AddMinutes(5));
        await Bookings.CheckIn(first.BookingId, new SaveCheckPointModel());
        _s.H.Clock.Set(start.AddHours(12));
        var done = await Bookings.CheckOut(first.BookingId, new SaveCheckPointModel());

        Assert.False(done.NeedsOrientation);
        var mine = (await Bookings.ListOwn(new BookingFilterModel { PageSize = 50 })).Items;
        var next = mine.Single(x => x.BookingId == second.BookingId);
        Assert.False(next.NeedsOrientation);
        Assert.Null(next.OrientationNote);
    }

    [Fact]
    public async Task TheBoard_ShowsWhenTheBookedClinicianIsNewToTheFacility()
    {
        var booking = await Book();
        _s.As(_s.FacilityManager);
        var shift = await _s.H.Get<IShiftService>().Get(booking.ShiftId);
        Assert.True(shift.NeedsOrientation);
    }

    [Fact]
    public async Task OnlyFacilityManagers_CanSetArrivalDetails()
    {
        var facilities = _s.H.Get<IFacilityService>();
        var model = new SaveFacilityUnitModel { Name = "ICU", UnitType = UnitTypeConstants.Icu, ReportToName = "Pat", ArrivalInstructions = "  Ask at the desk  " };

        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => facilities.UpdateUnit(_s.Facility.Id, _s.Icu.Id, model));

        _s.As(_s.Admin);
        var saved = await facilities.UpdateUnit(_s.Facility.Id, _s.Icu.Id, model);
        Assert.Equal("Ask at the desk", saved.ArrivalInstructions);
        Assert.Equal("Pat", saved.ReportToName);
        Assert.Null(saved.ParkingNotes);
    }

    [Fact]
    public async Task AThread_IsReadAndWrittenByTheClinician_TheFacilityAndAgencyStaff()
    {
        var booking = await Book();

        await Messages.Send(booking.BookingId, new CreateShiftMessageModel { Body = "Which entrance should I use?" });
        _s.H.Clock.Set(new DateTime(2026, 10, 14, 18, 5, 0, DateTimeKind.Utc));
        _s.As(_s.FacilityManager);
        var reply = await Messages.Send(booking.BookingId, new CreateShiftMessageModel { Body = "North entrance, ask for Dana." });
        Assert.False((await Messages.List(booking.BookingId)).First().IsMine);
        Assert.True(reply.IsMine);
        Assert.Equal(UserRoleConstants.FacilityManager, reply.SenderRole);

        _s.As(_s.Scheduler);
        Assert.Equal(2, (await Messages.List(booking.BookingId)).Count);
        _s.As(_s.NurseUser);
        var thread = await Messages.List(booking.BookingId);
        Assert.Equal(["Which entrance should I use?", "North entrance, ask for Dana."], thread.Select(x => x.Body));
        Assert.True(thread[0].IsMine);
    }

    [Fact]
    public async Task OnlyParticipants_CanReadTheThread()
    {
        var booking = await Book();
        await Messages.Send(booking.BookingId, new CreateShiftMessageModel { Body = "Hello" });

        var (_, otherUser) = _s.AddNurse("Dana", "Other");
        _s.As(otherUser);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Messages.List(booking.BookingId));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Messages.Send(booking.BookingId, new CreateShiftMessageModel { Body = "Hi" }));

        // A manager at another facility is not a participant either.
        _s.As(_s.Admin);
        var other = await _s.H.Get<IFacilityService>().Create(new SaveFacilityModel { Name = "Other Hospital", TimeZoneId = "America/Chicago", State = "TX", Latitude = 32.9, Longitude = -96.9 });
        var otherManager = new AppUser { Email = $"other-{Guid.NewGuid():N}@example.com", DisplayName = "Other Manager", Role = UserRoleConstants.FacilityManager, PasswordHash = PasswordHasher.Hash("x") };
        _s.Context.AppUser.Add(otherManager);
        _s.Context.FacilityUser.Add(new FacilityUser { AppUserId = otherManager.Id, FacilityId = other.FacilityId });
        await _s.Context.SaveChangesAsync();
        _s.As(otherManager);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Messages.List(booking.BookingId));
    }

    [Fact]
    public async Task ANewMessage_NotifiesTheOtherSide_AndNotTheSender()
    {
        var booking = await Book();

        await Messages.Send(booking.BookingId, new CreateShiftMessageModel { Body = "Running ten minutes early." });
        var toFacility = await _s.Context.NotificationLog.AsNoTracking().Where(x => x.Kind == NotificationKindConstants.MessageReceived).ToListAsync();
        Assert.All(toFacility, x => Assert.Equal(_s.FacilityManager.Id, x.RecipientUserId));
        Assert.NotEmpty(toFacility);

        _s.As(_s.FacilityManager);
        await Messages.Send(booking.BookingId, new CreateShiftMessageModel { Body = "Great, see you then." });
        var toClinician = await _s.Context.NotificationLog.AsNoTracking().Where(x => x.Kind == NotificationKindConstants.MessageReceived && x.ClinicianId == _s.Nurse.Id).ToListAsync();
        Assert.NotEmpty(toClinician);
        var sms = await _s.Context.NotificationOutbox.AsNoTracking().FirstAsync(x => x.Kind == NotificationKindConstants.MessageReceived && x.Channel == NotificationChannelConstants.Sms);
        Assert.Contains("New message from", sms.BodyText);
    }

    [Fact]
    public async Task AViewer_CanReadButNotWrite_AndABlankMessage_IsRefused()
    {
        var booking = await Book();
        await Messages.Send(booking.BookingId, new CreateShiftMessageModel { Body = "Hello" });
        await Assert.ThrowsAsync<RequestValidationException>(() => Messages.Send(booking.BookingId, new CreateShiftMessageModel { Body = "   " }));

        var viewer = new AppUser { Email = $"viewer-{Guid.NewGuid():N}@example.com", DisplayName = "Viewer", Role = UserRoleConstants.Viewer, PasswordHash = PasswordHasher.Hash("x") };
        _s.Context.AppUser.Add(viewer);
        await _s.Context.SaveChangesAsync();
        _s.As(viewer);
        Assert.Single(await Messages.List(booking.BookingId));
        await Assert.ThrowsAsync<ForbiddenException>(() => Messages.Send(booking.BookingId, new CreateShiftMessageModel { Body = "Hi" }));
    }

    [Fact]
    public async Task ACancelledBooking_HasNoThreadToWriteIn()
    {
        var booking = await Book();
        await Bookings.CancelByClinician(booking.BookingId, new CancelBookingModel { Reason = CancellationReasonConstants.ClinicianUnavailable });
        await Assert.ThrowsAsync<RequestValidationException>(() => Messages.Send(booking.BookingId, new CreateShiftMessageModel { Body = "Hello?" }));
    }
}
