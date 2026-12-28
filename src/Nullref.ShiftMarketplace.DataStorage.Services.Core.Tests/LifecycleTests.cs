using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Reliability.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>The shift lifecycle sweep and the reliability score (step 12).</summary>
public class LifecycleTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private async Task<(Guid ShiftId, Guid BookingId, DateTime Start)> BookedShift()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);
        var booking = await _s.H.Get<IBookingService>().Claim(shiftId);
        return (shiftId, booking.BookingId, await _s.StartOf(shiftId));
    }

    private Task Sweep() => _s.H.Create<ShiftLifecycleJob>().Process();

    [Fact]
    public async Task Sweep_SendsOneReminder_ThreeHoursBeforeTheShift_AndOnlyOnce()
    {
        var (_, _, start) = await BookedShift();
        _s.H.Clock.Set(start.AddHours(-2));

        await Sweep();
        await Sweep();

        Assert.Equal(1, await _s.Context.NotificationLog.CountAsync(x => x.Kind == NotificationKindConstants.ShiftReminder && x.Channel == NotificationChannelConstants.Log));
    }

    [Fact]
    public async Task Sweep_NobodyCheckedIn_MarksTheBookingNoShow_AndTheShiftUnfilled()
    {
        var (shiftId, bookingId, start) = await BookedShift();
        _s.H.Clock.Set(start.AddMinutes(ShiftLifecycleJob.NoShowAfterStartMinutes + 5));

        await Sweep();

        Assert.Equal(BookingStatusConstants.NoShow, (await _s.Context.Booking.AsNoTracking().FirstAsync(x => x.Id == bookingId)).Status);
        Assert.Equal(ShiftStatusConstants.Unfilled, (await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).Status);
        Assert.Equal(1, await _s.Context.ReliabilityEvent.CountAsync(x => x.Kind == ReliabilityEventConstants.NoShow));
        Assert.Equal(75m, (await _s.Context.Clinician.AsNoTracking().FirstAsync(x => x.Id == _s.Nurse.Id)).ReliabilityScore);
    }

    [Fact]
    public async Task Sweep_AnOpenShiftThatStartsWithNobodyBooked_BecomesUnfilled()
    {
        var shiftId = await _s.PostShift();
        _s.H.Clock.Set((await _s.StartOf(shiftId)).AddMinutes(1));

        await Sweep();

        Assert.Equal(ShiftStatusConstants.Unfilled, (await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).Status);
    }

    [Fact]
    public async Task Sweep_TwentyFourHoursBefore_FlagsAClinicianWhoNoLongerQualifies_WithoutCancelling()
    {
        var (_, bookingId, start) = await BookedShift();
        var acls = await _s.Context.ClinicianCredentialSnapshot.FirstAsync(x => x.ClinicianId == _s.Nurse.Id && x.Certification == CertificationConstants.Acls);
        acls.Status = CredentialStatusConstants.Expired;
        await _s.Context.SaveChangesAsync();
        _s.H.Clock.Set(start.AddHours(-20));

        await Sweep();

        Assert.Equal(1, await _s.Context.NotificationLog.CountAsync(x => x.Kind == NotificationKindConstants.EligibilityLost && x.ClinicianId == _s.Nurse.Id && x.Channel == NotificationChannelConstants.Log));
        Assert.Equal(BookingStatusConstants.Confirmed, (await _s.Context.Booking.AsNoTracking().FirstAsync(x => x.Id == bookingId)).Status);
        Assert.NotNull((await _s.Context.Booking.AsNoTracking().FirstAsync(x => x.Id == bookingId)).EligibilityRecheckTimestamp);
    }

    [Fact]
    public void Score_StartsAtOneHundred_AndEachEventCostsWhatItShould()
    {
        Assert.Equal(100m, ReliabilityService.Score([], []));
        Assert.Equal(90m, ReliabilityService.Score([ReliabilityEventConstants.LateCancel], []));
        Assert.Equal(75m, ReliabilityService.Score([ReliabilityEventConstants.NoShow], []));
        Assert.Equal(97m, ReliabilityService.Score([ReliabilityEventConstants.LateCheckIn], []));
    }

    [Fact]
    public void Score_IsClamped_AndRatingsMoveItALittle()
    {
        Assert.Equal(0m, ReliabilityService.Score([.. Enumerable.Repeat(ReliabilityEventConstants.NoShow, 6)], []));
        Assert.Equal(100m, ReliabilityService.Score([], [5, 5, 5]));                                  // +5 is capped at 100
        Assert.Equal(75m, ReliabilityService.Score([ReliabilityEventConstants.NoShow], [4, 4]));      // a neutral 4.0 changes nothing
        Assert.Equal(65m, ReliabilityService.Score([ReliabilityEventConstants.NoShow], [1, 1]));      // -15 is capped at -10: 75 - 10
    }
}
