using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Phone.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Phone.Services;
using Nullref.ShiftMarketplace.Integrations.Notifications.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>The clinician's phone preview.</summary>
public class PhoneTests : IDisposable
{
    private readonly Scenario _s = new();

    public PhoneTests()
    {
        // 18:00 UTC is 1 pm in Chicago: outside quiet hours.
        _s.H.Clock.Set(new DateTime(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc));
        var settings = _s.H.Get<NotificationSettings>();
        settings.EmailEnabled = true;
        settings.SmsEnabled = true;
        settings.PushEnabled = true;
        _s.Nurse.Phone = "+14695550123";
        _s.Nurse.SmsOptedIn = true;
        _s.Context.DeviceToken.Add(new DeviceToken { AppUserId = _s.NurseUser.Id, Token = "phone-test-token-0001", Platform = DevicePlatformConstants.Ios });
        _s.Context.SaveChanges();
    }

    public void Dispose() => _s.Dispose();

    private IPhoneService Phone => _s.H.Get<IPhoneService>();

    [Fact]
    public async Task AnOffer_ArrivesAsAText_AnEmail_AndAPush()
    {
        await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        _s.As(_s.Scheduler);

        var phone = await Phone.Get(_s.Nurse.Id);

        Assert.Equal("Casey Nurse", phone.Name);
        var text = Assert.Single(phone.Texts);
        Assert.False(text.FromClinician);
        Assert.EndsWith("Reply YES to book", text.Body);
        Assert.Contains("General Hospital", Assert.Single(phone.Emails).Subject);
        Assert.Contains("General Hospital", Assert.Single(phone.Pushes).Title);
    }

    [Fact]
    public async Task ReplyingYes_BooksTheShift_AndTheThreadShowsBothSides()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        _s.H.Clock.Set(new DateTime(2026, 10, 14, 18, 2, 0, DateTimeKind.Utc));
        _s.As(_s.Scheduler);

        var phone = await Phone.Reply(_s.Nurse.Id, new CreatePhoneReplyModel { Body = "YES" });

        Assert.Equal(_s.Nurse.Id, (await _s.Context.Booking.AsNoTracking().SingleAsync(x => x.ShiftId == shiftId)).ClinicianId);
        Assert.Equal([false, true, false], phone.Texts.Select(x => x.FromClinician)); // the offer, their YES, the confirmation
        Assert.StartsWith("Booked at", phone.Texts[^1].Body);
        Assert.Equal(_s.Scheduler.Id, _s.H.Get<UserContextModel>().UserId); // the person at the keyboard is the caller again
    }

    [Fact]
    public async Task AMessageHeldForQuietHours_IsNotShown_UntilItIsReleased()
    {
        _s.H.Clock.Set(new DateTime(2026, 10, 14, 4, 0, 0, DateTimeKind.Utc)); // 11 pm in Chicago
        await _s.PostShift();
        _s.As(_s.Scheduler);

        Assert.Empty((await Phone.Get(_s.Nurse.Id)).Texts);
        Assert.Single((await Phone.Get(_s.Nurse.Id)).Emails); // email has no quiet hours

        _s.H.Clock.Set(new DateTime(2026, 10, 14, 13, 1, 0, DateTimeKind.Utc));
        Assert.Single((await Phone.Get(_s.Nurse.Id)).Texts);
    }

    [Fact]
    public async Task StaffWithPhonePreview_Open_ButOthersAreRefused_UnlessTheDemoSwitchIsOn()
    {
        _s.As(_s.Admin);
        await Phone.Get(_s.Nurse.Id);
        _s.As(_s.Scheduler);
        await Phone.Get(_s.Nurse.Id);

        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<ForbiddenException>(() => Phone.Get(_s.Nurse.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => Phone.Reply(_s.Nurse.Id, new CreatePhoneReplyModel { Body = "YES" }));
        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => Phone.Get(_s.Nurse.Id));

        _s.H.Get<DemoSettings>().PhonePreviewForEveryone = true;
        _s.As(_s.FacilityManager);
        Assert.Equal(_s.Nurse.Id, (await Phone.Get(_s.Nurse.Id)).ClinicianId);
    }

    [Fact]
    public async Task AReply_NeedsAMessage_AndAClinicianWithANumber()
    {
        _s.As(_s.Scheduler);
        await Assert.ThrowsAsync<RequestValidationException>(() => Phone.Reply(_s.Nurse.Id, new CreatePhoneReplyModel { Body = "  " }));

        _s.Nurse.Phone = null;
        await _s.Context.SaveChangesAsync();
        await Assert.ThrowsAsync<RequestValidationException>(() => Phone.Reply(_s.Nurse.Id, new CreatePhoneReplyModel { Body = "YES" }));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Phone.Get(Guid.NewGuid()));
    }
}
