using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Notifications (decision D10, steps 9 and 14): favourites first, the daily throttle, and the kill switches.</summary>
public class NotificationTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    [Fact]
    public async Task FanOut_NotifiesFavouritesFirst_ThenByDistance()
    {
        var (near, _) = _s.AddNurse("Near", "Nurse");
        var (favorite, _) = _s.AddNurse("Fav", "Nurse");
        near.HomeLatitude = 32.80; near.HomeLongitude = -96.81;       // very close
        favorite.HomeLatitude = 33.2; favorite.HomeLongitude = -97.1;  // farther, but a favourite
        _s.Context.FacilityFavorite.Add(new FacilityFavorite { FacilityId = _s.Facility.Id, ClinicianId = favorite.Id });
        await _s.Context.SaveChangesAsync();

        await _s.PostShift();

        // The log is written in send order and the in-memory provider returns rows in insertion order.
        var offers = await _s.Context.NotificationLog.AsNoTracking()
            .Where(x => x.Kind == NotificationKindConstants.ShiftOffered && x.Channel == NotificationChannelConstants.Log)
            .ToListAsync();
        Assert.Equal(3, offers.Count);
        Assert.Equal(favorite.Id, offers[0].ClinicianId);
        Assert.Equal(near.Id, offers[1].ClinicianId);
    }

    [Fact]
    public async Task Throttle_HoldsAfterTheDailyLimit_AndLogsTheSkip()
    {
        _s.H.Get<NotificationSettings>().MaxOffersPerClinicianPerDay = 2;

        await _s.PostShift(new LocalDateTime(2026, 10, 20, 7, 0), new LocalDateTime(2026, 10, 20, 19, 0));
        await _s.PostShift(new LocalDateTime(2026, 10, 21, 7, 0), new LocalDateTime(2026, 10, 21, 19, 0));
        await _s.PostShift(new LocalDateTime(2026, 10, 22, 7, 0), new LocalDateTime(2026, 10, 22, 19, 0));

        var forNurse = _s.Context.NotificationLog.AsNoTracking().Where(x => x.ClinicianId == _s.Nurse.Id && x.Kind == NotificationKindConstants.ShiftOffered);
        Assert.Equal(2, await forNurse.CountAsync(x => x.Channel == NotificationChannelConstants.Log && x.Status == NotificationStatusConstants.Sent));
        var skipped = await forNurse.SingleAsync(x => x.Status == NotificationStatusConstants.Skipped && x.Reason == "Daily offer limit reached");
        Assert.Equal(NotificationChannelConstants.Log, skipped.Channel);
    }

    [Fact]
    public async Task WithBothKillSwitchesOff_NothingIsSentOnEmailOrPush()
    {
        await _s.PostShift();

        var rows = await _s.Context.NotificationLog.AsNoTracking().ToListAsync();
        Assert.NotEmpty(rows);
        Assert.DoesNotContain(rows, x => x.Channel != NotificationChannelConstants.Log && x.Status == NotificationStatusConstants.Sent);
        Assert.Contains(rows, x => x.Channel == NotificationChannelConstants.Email && x.Status == NotificationStatusConstants.Skipped && x.Reason == "Email kill switch is off");
        Assert.Contains(rows, x => x.Channel == NotificationChannelConstants.Push && x.Status == NotificationStatusConstants.Skipped && x.Reason == "Push kill switch is off");
    }

    [Fact]
    public async Task WithTheSwitchesOn_EmailIsQueuedInTheOutbox_AndPushFailsWithoutADeviceToken()
    {
        var settings = _s.H.Get<NotificationSettings>();
        settings.EmailEnabled = true;
        settings.PushEnabled = true;

        await _s.PostShift();

        var rows = await _s.Context.NotificationLog.AsNoTracking().ToListAsync();
        Assert.DoesNotContain(rows, x => x.Channel != NotificationChannelConstants.Log && x.Status == NotificationStatusConstants.Sent);
        Assert.Contains(rows, x => x.Channel == NotificationChannelConstants.Email && x.Status == NotificationStatusConstants.Queued && x.OutboxMessageId != null);
        Assert.Contains(rows, x => x.Channel == NotificationChannelConstants.Push && x.Status == NotificationStatusConstants.Failed && x.Reason == "No device token registered");
    }
}
