using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>
/// Claiming, requesting, cancelling and working shifts. These run on the in-memory provider, which
/// enforces neither the advisory lock nor the filtered unique index; the simultaneous-claim test on PostgreSQL is in
/// <see cref="PostgresConcurrencyTests"/>.
/// </summary>
public class BookingTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private IBookingService Bookings => _s.H.Get<IBookingService>();

    [Fact]
    public async Task Claim_InstantBook_BooksTheClinician_AndFillsTheShift()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);

        var booking = await Bookings.Claim(shiftId);

        Assert.Equal(BookingStatusConstants.Confirmed, booking.Status);
        Assert.Equal(ShiftStatusConstants.Filled, (await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).Status);
        Assert.Null(booking.BillRate);        // a clinician never sees the bill rate
        Assert.Equal(62m, booking.PayRate);
    }

    [Fact]
    public async Task Claim_WhenAnotherClinicianGotThereFirst_IsJustTaken_409()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        var (_, secondUser) = _s.AddNurse("Dana", "Second");

        _s.As(_s.NurseUser);
        await Bookings.Claim(shiftId);
        _s.As(secondUser);

        await Assert.ThrowsAsync<EntityExistsException>(() => Bookings.Claim(shiftId));
        Assert.Equal(1, await _s.Context.Booking.CountAsync(x => x.ShiftId == shiftId));
    }

    [Fact]
    public async Task Claim_ByAClinicianWhoFailsARequirement_IsRejected_AndNothingIsBooked()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        var (_, uncredentialed) = _s.AddNurse("Eli", "Nocreds", credentialed: false);
        _s.As(uncredentialed);

        await Assert.ThrowsAsync<RequestValidationException>(() => Bookings.Claim(shiftId));
        Assert.Empty(await _s.Context.Booking.ToListAsync());
        Assert.Equal(ShiftStatusConstants.Open, (await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).Status);
    }

    [Fact]
    public async Task Claim_OfARequestModeShift_IsRefused_AndRequestOfAnInstantShiftToo()
    {
        var requestShift = await _s.PostShift();
        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<RequestValidationException>(() => Bookings.Claim(requestShift));

        var instantShift = await _s.PostShift(new NodaTime.LocalDateTime(2026, 10, 22, 7, 0), new NodaTime.LocalDateTime(2026, 10, 22, 19, 0), ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<RequestValidationException>(() => Bookings.Request(instantShift, new RequestShiftModel()));
    }

    [Fact]
    public async Task Claim_OfAnOverlappingShift_IsRejected()
    {
        var first = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        var overlapping = await _s.PostShift(new NodaTime.LocalDateTime(2026, 10, 20, 15, 0), new NodaTime.LocalDateTime(2026, 10, 21, 3, 0));
        _s.As(_s.NurseUser);

        await Bookings.Claim(first);

        await Assert.ThrowsAsync<RequestValidationException>(() => Bookings.Claim(overlapping));
    }

    [Fact]
    public async Task RequestMode_AcceptBooksOne_DeclinesTheRest_AndRanksFavouritesFirst()
    {
        var shiftId = await _s.PostShift();
        var (second, secondUser) = _s.AddNurse("Dana", "Second");
        _s.Context.FacilityFavorite.Add(new FacilityFavorite { FacilityId = _s.Facility.Id, ClinicianId = second.Id });
        await _s.Context.SaveChangesAsync();

        _s.As(_s.NurseUser);
        await Bookings.Request(shiftId, new RequestShiftModel { Note = "I can do it" });
        _s.As(secondUser);
        await Bookings.Request(shiftId, new RequestShiftModel());

        _s.As(_s.FacilityManager);
        var requests = await Bookings.ListRequests(shiftId);
        Assert.Equal(second.Id, requests[0].ClinicianId);   // the favourite is ranked first
        Assert.Equal(1, requests[0].Rank);

        var booking = await Bookings.Accept(shiftId, requests[0].RequestId);

        Assert.Equal(second.Id, booking.ClinicianId);
        var after = await Bookings.ListRequests(shiftId);
        Assert.Contains(after, x => x.ClinicianId == second.Id && x.Status == ShiftRequestStatusConstants.Accepted);
        Assert.Contains(after, x => x.ClinicianId == _s.Nurse.Id && x.Status == ShiftRequestStatusConstants.Declined);
    }

    [Fact]
    public async Task ClinicianCancel_InsideTheWindow_WritesALateCancel_AndReopensTheShift()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);
        var booking = await Bookings.Claim(shiftId);
        // The window is 24 hours; move the clock to 6 hours before the start.
        _s.H.Clock.Set((await _s.StartOf(shiftId)).AddHours(-6));

        await Bookings.CancelByClinician(booking.BookingId, new CancelBookingModel { Reason = CancellationReasonConstants.ClinicianUnavailable });

        Assert.Equal(1, await _s.Context.ReliabilityEvent.CountAsync(x => x.Kind == ReliabilityEventConstants.LateCancel && x.ClinicianId == _s.Nurse.Id));
        Assert.Equal(ShiftStatusConstants.Open, (await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).Status);
        Assert.True((await _s.Context.Clinician.AsNoTracking().FirstAsync(x => x.Id == _s.Nurse.Id)).ReliabilityScore < 100m);
    }

    [Fact]
    public async Task ClinicianCancel_OutsideTheWindow_WritesNoReliabilityEvent()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);
        var booking = await Bookings.Claim(shiftId);

        await Bookings.CancelByClinician(booking.BookingId, new CancelBookingModel { Reason = CancellationReasonConstants.ClinicianUnavailable });

        Assert.Empty(await _s.Context.ReliabilityEvent.ToListAsync());
    }

    [Theory]
    [InlineData(6, 40)]    // inside the facility's 24-hour window: the fee line is owed
    [InlineData(48, 0)]    // outside it: none
    public async Task FacilityCancel_AppliesTheConfiguredFee_OnlyInsideItsWindow(int hoursBeforeStart, int expectedFee)
    {
        var facility = await _s.Context.Facility.FirstAsync(x => x.Id == _s.Facility.Id);
        facility.FacilityCancelFeeAmount = 40m;
        await _s.Context.SaveChangesAsync();
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);
        await Bookings.Claim(shiftId);
        _s.H.Clock.Set((await _s.StartOf(shiftId)).AddHours(-hoursBeforeStart));

        _s.As(_s.FacilityManager);
        await _s.H.Get<IShiftService>().Cancel(shiftId, new CancelShiftModel { Reason = CancellationReasonConstants.FacilityCensusLow });

        var booking = await _s.Context.Booking.AsNoTracking().FirstAsync(x => x.ShiftId == shiftId);
        Assert.Equal(BookingStatusConstants.CancelledByFacility, booking.Status);
        Assert.Equal(expectedFee, booking.CancellationFeeAmount);
        Assert.Equal(expectedFee > 0 ? 1 : 0, await _s.Context.TimesheetPush.CountAsync());
    }

    [Fact]
    public async Task CheckIn_Late_WritesAReliabilityEvent_AndCheckOutCompletesAndQueuesTimesheets()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);
        var booking = await Bookings.Claim(shiftId);
        var start = await _s.StartOf(shiftId);

        _s.H.Clock.Set(start.AddMinutes(30));    // grace is 15 minutes
        await Bookings.CheckIn(booking.BookingId, new SaveCheckPointModel());
        _s.H.Clock.Set(start.AddHours(12));
        var done = await Bookings.CheckOut(booking.BookingId, new SaveCheckPointModel());

        Assert.Equal(BookingStatusConstants.Completed, done.Status);
        Assert.Equal(ShiftStatusConstants.Completed, (await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).Status);
        Assert.Equal(1, await _s.Context.ReliabilityEvent.CountAsync(x => x.Kind == ReliabilityEventConstants.LateCheckIn));

        // The hours wait for the facility to sign them off before Timesheets hears about them (step 39).
        Assert.Empty(await _s.Context.TimesheetPush.ToListAsync());
        _s.As(_s.FacilityManager);
        await _s.H.Get<ISignOffService>().Approve(booking.BookingId, new SaveSignOffModel());
        Assert.Equal(TimesheetPushStatusConstants.Pending, (await _s.Context.TimesheetPush.SingleAsync()).Status);

        Assert.Equal(1, await _s.H.Get<ITimesheetPushService>().ProcessPending());
        Assert.Equal(TimesheetPushStatusConstants.Sent, (await _s.Context.TimesheetPush.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task CheckIn_TooEarly_IsRejected()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);
        var booking = await Bookings.Claim(shiftId);

        await Assert.ThrowsAsync<RequestValidationException>(() => Bookings.CheckIn(booking.BookingId, new SaveCheckPointModel()));
    }
}
