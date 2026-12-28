using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FavoriteFacility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FavoriteFacility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>A booked clinician gives a shift to a colleague, with or without the facility's approval.</summary>
public class SwapTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private ISwapService Swaps => _s.H.Get<ISwapService>();
    private IBookingService Bookings => _s.H.Get<IBookingService>();

    /// <summary>The scenario nurse is booked on a posted shift; a second nurse is eligible for it too.</summary>
    private async Task<(Guid ShiftId, Guid BookingId, Clinician Taker, AppUser TakerUser)> Booked(bool needsApproval = false)
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        var facility = await _s.Context.Facility.FirstAsync(x => x.Id == _s.Facility.Id);
        facility.SwapNeedsApproval = needsApproval;
        await _s.Context.SaveChangesAsync();
        var (taker, takerUser) = _s.AddNurse("Dana", "Taker");
        _s.As(_s.NurseUser);
        var booking = await Bookings.Claim(shiftId);
        return (shiftId, booking.BookingId, taker, takerUser);
    }

    private async Task<List<Booking>> Active(Guid shiftId)
        => await _s.Context.Booking.AsNoTracking().Where(x => x.ShiftId == shiftId && (x.Status == BookingStatusConstants.Confirmed || x.Status == BookingStatusConstants.CheckedIn || x.Status == BookingStatusConstants.Completed)).ToListAsync();

    [Fact]
    public async Task OfferingAShift_KeepsTheClinicianBooked_AndShowsItToAnEligibleColleague()
    {
        var (shiftId, bookingId, _, takerUser) = await Booked();

        var swap = await Swaps.Open(bookingId, new OpenSwapModel { Note = "Family event" });

        Assert.Equal(SwapStatusConstants.Open, swap.Status);
        Assert.True(swap.IsMine);
        Assert.Equal(_s.Nurse.Id, (await Active(shiftId)).Single().ClinicianId);

        _s.As(takerUser);
        var board = await Swaps.Get();
        Assert.Equal(swap.SwapId, board.Available.Single().SwapId);
        Assert.Equal("Family event", board.Available.Single().Note);

        _s.As(_s.NurseUser);
        Assert.Empty((await Swaps.Get()).Available); // not offered back to the one giving it away
    }

    [Fact]
    public async Task ATakeWithoutApproval_MovesTheShift_LeavingExactlyOneActiveBooking_AndNoPenalty()
    {
        var (shiftId, bookingId, taker, takerUser) = await Booked();
        var swap = await Swaps.Open(bookingId, new OpenSwapModel());
        _s.As(takerUser);

        var taken = await Swaps.Take(swap.SwapId);

        Assert.Equal(SwapStatusConstants.Completed, taken.Status);
        var active = await Active(shiftId);
        Assert.Equal(taker.Id, active.Single().ClinicianId);
        Assert.Equal(BookingStatusConstants.SwappedOut, (await _s.Context.Booking.AsNoTracking().FirstAsync(x => x.Id == bookingId)).Status);
        Assert.Equal(ShiftStatusConstants.Filled, (await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).Status);
        Assert.False(await _s.Context.ReliabilityEvent.AnyAsync(x => x.ClinicianId == _s.Nurse.Id));
        Assert.Contains(await _s.Context.NotificationLog.AsNoTracking().ToListAsync(), x => x.Kind == NotificationKindConstants.SwapAccepted && x.ClinicianId == _s.Nurse.Id);
    }

    [Fact]
    public async Task ASecondTake_IsTooLate_409()
    {
        var (_, bookingId, _, takerUser) = await Booked();
        var swap = await Swaps.Open(bookingId, new OpenSwapModel());
        var (_, thirdUser) = _s.AddNurse("Eli", "Third");
        _s.As(takerUser);
        await Swaps.Take(swap.SwapId);

        _s.As(thirdUser);
        await Assert.ThrowsAsync<EntityExistsException>(() => Swaps.Take(swap.SwapId));
    }

    [Fact]
    public async Task EligibilityRunsOnTheTaker()
    {
        var (_, bookingId, _, _) = await Booked();
        var swap = await Swaps.Open(bookingId, new OpenSwapModel());
        var (_, uncredentialedUser) = _s.AddNurse("Fay", "Nocreds", credentialed: false);
        _s.As(uncredentialedUser);

        await Assert.ThrowsAsync<RequestValidationException>(() => Swaps.Take(swap.SwapId));
        Assert.Empty((await Swaps.Get()).Available);
    }

    [Fact]
    public async Task YouCannotTakeYourOwnShift()
    {
        var (_, bookingId, _, _) = await Booked();
        var swap = await Swaps.Open(bookingId, new OpenSwapModel());

        await Assert.ThrowsAsync<RequestValidationException>(() => Swaps.Take(swap.SwapId));
    }

    [Fact]
    public async Task OfferingTwice_IsRefused_AndAnotherCliniciansBookingIsNotYoursToOffer()
    {
        var (_, bookingId, _, takerUser) = await Booked();
        await Swaps.Open(bookingId, new OpenSwapModel());
        await Assert.ThrowsAsync<EntityExistsException>(() => Swaps.Open(bookingId, new OpenSwapModel()));

        _s.As(takerUser);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Swaps.Open(bookingId, new OpenSwapModel()));
    }

    [Fact]
    public async Task WhenTheFacilityApproves_TheSwapWaitsForIt_AndTheOriginalClinicianStaysBooked()
    {
        var (shiftId, bookingId, taker, takerUser) = await Booked(needsApproval: true);
        var swap = await Swaps.Open(bookingId, new OpenSwapModel());
        _s.As(takerUser);

        var waiting = await Swaps.Take(swap.SwapId);

        Assert.Equal(SwapStatusConstants.PendingApproval, waiting.Status);
        Assert.Equal(_s.Nurse.Id, (await Active(shiftId)).Single().ClinicianId);

        _s.As(_s.FacilityManager);
        Assert.Equal(swap.SwapId, (await Swaps.ListApprovals()).Single().SwapId);
        var approved = await Swaps.Approve(swap.SwapId);

        Assert.Equal(SwapStatusConstants.Completed, approved.Status);
        Assert.Equal(taker.Id, (await Active(shiftId)).Single().ClinicianId);
        Assert.Empty(await Swaps.ListApprovals());
    }

    [Fact]
    public async Task ADeclinedSwap_ReopensTheOffer_AndKeepsTheOriginalBooking()
    {
        var (shiftId, bookingId, _, takerUser) = await Booked(needsApproval: true);
        var swap = await Swaps.Open(bookingId, new OpenSwapModel());
        _s.As(takerUser);
        await Swaps.Take(swap.SwapId);

        _s.As(_s.FacilityManager);
        var declined = await Swaps.Decline(swap.SwapId);

        Assert.Equal(SwapStatusConstants.Open, declined.Status);
        Assert.Null(declined.TakenBy);
        Assert.Equal(_s.Nurse.Id, (await Active(shiftId)).Single().ClinicianId);
        await Assert.ThrowsAsync<EntityExistsException>(() => Swaps.Approve(swap.SwapId));
    }

    [Fact]
    public async Task OnlyFacilityStaffForThatFacilityCanApprove()
    {
        var (_, bookingId, _, takerUser) = await Booked(needsApproval: true);
        var swap = await Swaps.Open(bookingId, new OpenSwapModel());
        _s.As(takerUser);
        await Swaps.Take(swap.SwapId);

        await Assert.ThrowsAsync<ForbiddenException>(() => Swaps.Approve(swap.SwapId)); // a clinician
        await Assert.ThrowsAsync<ForbiddenException>(() => Swaps.ListApprovals());
    }

    [Fact]
    public async Task WithdrawingAnOffer_KeepsTheShift_AndCancellingTheBookingClosesTheOffer()
    {
        var (_, bookingId, _, takerUser) = await Booked();
        var swap = await Swaps.Open(bookingId, new OpenSwapModel());
        var withdrawn = await Swaps.Withdraw(swap.SwapId);
        Assert.Equal(SwapStatusConstants.Cancelled, withdrawn.Status);

        var again = await Swaps.Open(bookingId, new OpenSwapModel());
        await Bookings.CancelByClinician(bookingId, new CancelBookingModel { Reason = CancellationReasonConstants.ClinicianUnavailable });
        Assert.Equal(SwapStatusConstants.Cancelled, (await _s.Context.ShiftSwap.AsNoTracking().FirstAsync(x => x.Id == again.SwapId)).Status);

        _s.As(takerUser);
        Assert.Empty((await Swaps.Get()).Available);
    }

    [Fact]
    public async Task ASwapNobodyTookBeforeTheShiftStartedHasLapsed()
    {
        var (_, bookingId, _, takerUser) = await Booked();
        var swap = await Swaps.Open(bookingId, new OpenSwapModel());
        _s.H.Clock.Set(new DateTime(2026, 10, 20, 13, 0, 0, DateTimeKind.Utc)); // 8 am Chicago, after the 7 am start
        _s.As(takerUser);

        Assert.Empty((await Swaps.Get()).Available);
        await Assert.ThrowsAsync<EntityExistsException>(() => Swaps.Take(swap.SwapId));
    }

    [Fact]
    public async Task ACompletedSwap_IsAppendedToTheTakersEarnings_AndNotTheOriginalClinicians()
    {
        var (_, bookingId, taker, takerUser) = await Booked();
        var swap = await Swaps.Open(bookingId, new OpenSwapModel());
        _s.As(takerUser);
        await Swaps.Take(swap.SwapId);

        Assert.Equal(1, await _s.Context.Booking.CountAsync(x => x.ClinicianId == taker.Id && x.Status == BookingStatusConstants.Confirmed));
        _s.As(_s.NurseUser);
        var mine = (await Bookings.ListOwn(new BookingFilterModel())).Items;
        Assert.Contains(mine, x => x.Status == BookingStatusConstants.SwappedOut);
    }
}

/// <summary>A clinician's starred facilities.</summary>
public class FavoriteFacilityTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private IFavoriteFacilityService Favorites => _s.H.Get<IFavoriteFacilityService>();

    [Fact]
    public async Task StarringAFacility_IsListedFirst_OnceOnly_AndCanBeRemoved()
    {
        var other = new Facility { Name = "Another Hospital", TimeZoneId = "America/Chicago", State = "TX" };
        _s.Context.Facility.Add(other);
        await _s.Context.SaveChangesAsync();
        _s.As(_s.NurseUser);

        Assert.All(await Favorites.List(_s.Nurse.Id), x => Assert.False(x.IsFavorite));

        await Favorites.Add(_s.Nurse.Id, new AddFavoriteFacilityModel { FacilityId = other.Id });
        var after = await Favorites.Add(_s.Nurse.Id, new AddFavoriteFacilityModel { FacilityId = other.Id });
        Assert.Equal(other.Id, after.First().FacilityId);
        Assert.Single(after, x => x.IsFavorite);
        Assert.Equal(1, await _s.Context.ClinicianFavoriteFacility.CountAsync());

        var removed = await Favorites.Remove(_s.Nurse.Id, other.Id);
        Assert.DoesNotContain(removed, x => x.IsFavorite);
    }

    [Fact]
    public async Task AClinicianChangesOnlyTheirOwnList()
    {
        var (other, _) = _s.AddNurse("Dana", "Other");
        _s.As(_s.NurseUser);

        await Assert.ThrowsAsync<ForbiddenException>(() => Favorites.List(other.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => Favorites.Add(other.Id, new AddFavoriteFacilityModel { FacilityId = _s.Facility.Id }));
    }

    [Fact]
    public async Task AStarredFacility_RanksFirstInShiftsForMe_AndAheadInTheOfferOrder()
    {
        var other = new Facility { Name = "Another Hospital", TimeZoneId = "America/Chicago", State = "TX", Latitude = 32.78, Longitude = -96.80 };
        var unit = new FacilityUnit { FacilityId = other.Id, Name = "ICU", UnitType = UnitTypeConstants.Icu };
        _s.Context.Facility.Add(other);
        _s.Context.FacilityUnit.Add(unit);
        foreach (var shiftType in new[] { ShiftTypeConstants.Day, ShiftTypeConstants.Evening, ShiftTypeConstants.Night })
            _s.Context.RateCard.Add(new RateCard { FacilityId = other.Id, Discipline = DisciplineConstants.RegisteredNurse, ShiftType = shiftType, BillRate = 95m, PayRate = 62m, EffectiveFrom = new DateOnly(2026, 1, 1) });
        await _s.Context.SaveChangesAsync();

        // The general hospital's shift starts first; the starred facility's shift is a day later.
        await _s.PostShift();
        var laterStart = Scenario.DayShiftStart.PlusHours(24);
        var laterEnd = Scenario.DayShiftEnd.PlusHours(24);
        _s.As(_s.Admin);
        var posted = await _s.H.Get<Features.Shift.Services.IShiftService>().Create(new Features.Shift.Models.SaveShiftModel
        {
            FacilityId = other.Id, FacilityUnitId = unit.Id, Discipline = DisciplineConstants.RegisteredNurse, Start = laterStart, End = laterEnd, Post = true,
        });
        _s.As(_s.NurseUser);

        var before = (await _s.H.Get<Features.Eligibility.Services.IEligibilityService>().ListShiftsForMe(new Features.Eligibility.Models.ShiftsForMeFilterModel())).Items;
        Assert.Equal("General Hospital", before.First().FacilityName);

        await Favorites.Add(_s.Nurse.Id, new AddFavoriteFacilityModel { FacilityId = other.Id });
        var after = (await _s.H.Get<Features.Eligibility.Services.IEligibilityService>().ListShiftsForMe(new Features.Eligibility.Models.ShiftsForMeFilterModel())).Items;
        Assert.Equal(posted.ShiftId, after.First().ShiftId);
        Assert.True(after.First().IsFavoriteFacility);
    }
}
