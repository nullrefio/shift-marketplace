using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Message.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Message.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Outbox.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Outbox.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShortLink.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;
using Nullref.ShiftMarketplace.Integrations.Notifications.Services;
using Nullref.ShiftMarketplace.Integrations.Notifications.Templates;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Transports, outbox and templates.</summary>
public class MessagingTests : IDisposable
{
    private readonly Scenario _s = new();

    public MessagingTests()
    {
        // 18:00 UTC is 1 pm in Chicago: outside quiet hours.
        _s.H.Clock.Set(new DateTime(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc));
        var settings = _s.H.Get<NotificationSettings>();
        settings.EmailEnabled = true;
        settings.SmsEnabled = true;
        settings.PushEnabled = true;
        _s.Nurse.Phone = "+14695550123";
        _s.Nurse.SmsOptedIn = true;
        _s.Context.SaveChanges();
    }

    public void Dispose() => _s.Dispose();

    private Task<List<NotificationOutbox>> Outbox(NotificationChannelConstants? channel = null)
        => _s.Context.NotificationOutbox.AsNoTracking().Where(x => x.ClinicianId == _s.Nurse.Id && (channel == null || x.Channel == channel)).ToListAsync();

    [Fact]
    public async Task Offer_ToAnOptedInClinician_ProducesOneTextAndOneEmail_WithTheMergeFields()
    {
        await _s.PostShift();

        var sms = Assert.Single(await Outbox(NotificationChannelConstants.Sms), x => x.Kind == NotificationKindConstants.ShiftOffered);
        Assert.Equal("+14695550123", sms.ToAddress);
        Assert.Equal(NotificationStatusConstants.Queued, sms.Status);
        Assert.Contains("General Hospital", sms.BodyText);
        Assert.Contains("Tue Oct 20 7a-7p", sms.BodyText);
        Assert.Matches(@"http://localhost:5734/s/[A-Za-z0-9]{8} Reply YES to request$", sms.BodyText);
        Assert.True(sms.BodyText.Length <= 160);
        Assert.StartsWith("sm_", sms.ProviderMessageId);

        var email = Assert.Single(await Outbox(NotificationChannelConstants.Email), x => x.Kind == NotificationKindConstants.ShiftOffered);
        Assert.Contains("Hi Casey", email.BodyText);
        Assert.Contains("General Hospital", email.Subject);
        Assert.Contains("General Hospital", email.BodyHtml);
        Assert.Equal("ShiftOffered.Email", email.TemplateKey);

        var log = await _s.Context.NotificationLog.AsNoTracking().Where(x => x.ClinicianId == _s.Nurse.Id && x.Channel == NotificationChannelConstants.Sms).ToListAsync();
        Assert.Equal(sms.Id, Assert.Single(log).OutboxMessageId);
    }

    [Fact]
    public async Task TheTextAndTheEmailLinkToTheSameShortLink_AndItResolvesToTheShift()
    {
        var shiftId = await _s.PostShift();

        var sms = (await Outbox(NotificationChannelConstants.Sms)).Single();
        var code = System.Text.RegularExpressions.Regex.Match(sms.BodyText, @"/s/([A-Za-z0-9]{8})").Groups[1].Value;
        var email = (await Outbox(NotificationChannelConstants.Email)).Single();
        Assert.Contains($"/s/{code}", email.BodyText);

        _s.As(_s.NurseUser);
        var target = await _s.H.Get<IShortLinkService>().ResolveLink(code);
        Assert.Equal(shiftId, target.ShiftId);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _s.H.Get<IShortLinkService>().ResolveLink("nope1234"));
    }

    [Fact]
    public async Task QuietHours_HoldTheText_UntilTheyEnd_ThenTheJobSendsIt()
    {
        _s.H.Clock.Set(new DateTime(2026, 10, 14, 12, 0, 0, DateTimeKind.Utc)); // 7 am in Chicago

        await _s.PostShift();

        var sms = (await Outbox(NotificationChannelConstants.Sms)).Single();
        Assert.Equal(new DateTime(2026, 10, 14, 13, 0, 0, DateTimeKind.Utc), sms.NotBeforeTimestamp);
        var email = (await Outbox(NotificationChannelConstants.Email)).Single();
        Assert.Null(email.NotBeforeTimestamp);

        var job = _s.H.Create<OutboxDeliveryJob>();
        await job.Advance();
        Assert.Equal(NotificationStatusConstants.Queued, (await _s.Context.NotificationOutbox.AsNoTracking().SingleAsync(x => x.Id == sms.Id)).Status);

        _s.H.Clock.Set(new DateTime(2026, 10, 14, 13, 1, 0, DateTimeKind.Utc));
        await job.Advance();
        Assert.Equal(NotificationStatusConstants.Sent, (await _s.Context.NotificationOutbox.AsNoTracking().SingleAsync(x => x.Id == sms.Id)).Status);
    }

    [Fact]
    public async Task DeliveryJob_MovesAMessage_QueuedToSentToDelivered_AndTheLogFollows()
    {
        await _s.PostShift();
        var email = (await Outbox(NotificationChannelConstants.Email)).Single();
        var job = _s.H.Create<OutboxDeliveryJob>();

        await job.Advance();
        var sent = await _s.Context.NotificationOutbox.AsNoTracking().SingleAsync(x => x.Id == email.Id);
        Assert.Equal(NotificationStatusConstants.Sent, sent.Status);
        Assert.NotNull(sent.SentTimestamp);

        await job.Advance(); // the delivery lag has not passed
        Assert.Equal(NotificationStatusConstants.Sent, (await _s.Context.NotificationOutbox.AsNoTracking().SingleAsync(x => x.Id == email.Id)).Status);

        _s.H.Clock.Set(_s.H.Clock.CurrentDate.AddSeconds(6));
        await job.Advance();
        var delivered = await _s.Context.NotificationOutbox.AsNoTracking().SingleAsync(x => x.Id == email.Id);
        Assert.Equal(NotificationStatusConstants.Delivered, delivered.Status);
        Assert.NotNull(delivered.DeliveredTimestamp);
        Assert.Equal(NotificationStatusConstants.Delivered, (await _s.Context.NotificationLog.AsNoTracking().SingleAsync(x => x.OutboxMessageId == email.Id)).Status);
    }

    [Fact]
    public async Task TextKillSwitchOff_SkipsTheText_AndWritesNothingToTheOutbox()
    {
        _s.H.Get<NotificationSettings>().SmsEnabled = false;

        await _s.PostShift();

        Assert.Empty(await Outbox(NotificationChannelConstants.Sms));
        Assert.Contains(await _s.Context.NotificationLog.AsNoTracking().ToListAsync(),
            x => x.Channel == NotificationChannelConstants.Sms && x.Status == NotificationStatusConstants.Skipped && x.Reason == "Text kill switch is off");
    }

    [Fact]
    public async Task WithoutConsentOrAPhone_NoTextIsSent()
    {
        _s.Nurse.SmsOptedIn = false;
        await _s.Context.SaveChangesAsync();
        await _s.PostShift();
        Assert.Empty(await Outbox(NotificationChannelConstants.Sms));
        Assert.Contains(await _s.Context.NotificationLog.AsNoTracking().ToListAsync(), x => x.Channel == NotificationChannelConstants.Sms && x.Reason == "No text consent");

        _s.Nurse.SmsOptedIn = true;
        _s.Nurse.Phone = null;
        await _s.Context.SaveChangesAsync();
        await _s.PostShift(new NodaTime.LocalDateTime(2026, 10, 21, 7, 0), new NodaTime.LocalDateTime(2026, 10, 21, 19, 0));
        Assert.Contains(await _s.Context.NotificationLog.AsNoTracking().ToListAsync(), x => x.Channel == NotificationChannelConstants.Sms && x.Reason == "No phone number");
    }

    [Fact]
    public async Task APushIsQueued_WhenTheRecipientHasADeviceToken()
    {
        _s.Context.DeviceToken.Add(new DeviceToken { AppUserId = _s.NurseUser.Id, Token = "fcm-token-0123456789abcdef", Platform = DevicePlatformConstants.Android });
        await _s.Context.SaveChangesAsync();

        await _s.PostShift();

        var push = (await Outbox(NotificationChannelConstants.Push)).Single();
        Assert.Equal("device:89abcdef", push.ToAddress);
        Assert.Contains("General Hospital", push.BodyText);
    }

    [Fact]
    public async Task ATransportThatIsNotSimulated_ReportsItIsNotConfigured_InsteadOfSending()
    {
        _s.H.Get<TransportSettings>().Email = "Live";

        await _s.PostShift();

        Assert.Empty(await Outbox(NotificationChannelConstants.Email));
        Assert.Contains(await _s.Context.NotificationLog.AsNoTracking().ToListAsync(),
            x => x.Channel == NotificationChannelConstants.Email && x.Status == NotificationStatusConstants.Failed && x.Reason == "No email transport is configured");
    }

    [Fact]
    public async Task AnAdminsTemplate_ReplacesTheBuiltInWording()
    {
        _s.As(_s.Admin);
        var saved = await _s.H.Get<IMessageService>().SaveTemplate(NotificationKindConstants.ShiftOffered, NotificationChannelConstants.Sms,
            new SaveMessageTemplateModel { BodyText = "OPEN {{discipline}} at {{facility}} {{whenShort}} {{link}}" });
        Assert.True(saved.IsCustom);

        await _s.PostShift();

        var sms = (await Outbox(NotificationChannelConstants.Sms)).Single();
        Assert.StartsWith("OPEN RN at General Hospital Tue Oct 20 7a-7p http", sms.BodyText);
        Assert.Equal("ShiftOffered.Sms.Custom", sms.TemplateKey);

        _s.As(_s.Admin);
        await _s.H.Get<IMessageService>().ResetTemplate(NotificationKindConstants.ShiftOffered, NotificationChannelConstants.Sms);
        var list = await _s.H.Get<IMessageService>().ListTemplates();
        Assert.False(list.Single(x => x.Kind == NotificationKindConstants.ShiftOffered && x.Channel == NotificationChannelConstants.Sms).IsCustom);
    }

    [Fact]
    public async Task TheEditor_RefusesAnUnknownPlaceholder_ATextThatIsTooLong_AndNonAdmins()
    {
        _s.As(_s.Admin);
        var service = _s.H.Get<IMessageService>();
        var unknown = await Assert.ThrowsAsync<RequestValidationException>(() => service.SaveTemplate(NotificationKindConstants.ShiftOffered, NotificationChannelConstants.Sms,
            new SaveMessageTemplateModel { BodyText = "Hi {{nickname}} {{link}}" }));
        Assert.Contains("{{nickname}}", string.Join(" ", unknown.Data.Values.Cast<object>().Select(x => x.ToString())) + unknown.ToString());

        await Assert.ThrowsAsync<RequestValidationException>(() => service.SaveTemplate(NotificationKindConstants.ShiftOffered, NotificationChannelConstants.Sms,
            new SaveMessageTemplateModel { BodyText = new string('x', 170) }));
        await Assert.ThrowsAsync<RequestValidationException>(() => service.SaveTemplate(NotificationKindConstants.ShiftOffered, NotificationChannelConstants.Email,
            new SaveMessageTemplateModel { BodyText = "No headline" }));

        _s.As(_s.Scheduler);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.ListTemplates());
    }

    [Fact]
    public async Task ThePreview_FillsSampleValues_AndCountsTheTextLength()
    {
        _s.As(_s.Admin);
        var preview = await _s.H.Get<IMessageService>().PreviewTemplate(NotificationKindConstants.ShiftOffered, NotificationChannelConstants.Sms,
            new SaveMessageTemplateModel { BodyText = "{{facility}} needs a {{discipline}}: {{link}}" });

        Assert.Equal("Riverside Medical Center needs a RN: https://shiftmarketplace.cc/s/aB3dE9xK", preview.Text);
        Assert.Equal(preview.Text.Length, preview.Length);
        Assert.Equal(160, preview.Limit);
    }

    [Fact]
    public async Task AClinicianReadsOwnMessagesOnly_AndStaffCanReadAnyThroughTheLog()
    {
        await _s.PostShift();
        var (other, otherUser) = _s.AddNurse("Other", "Nurse");

        _s.As(_s.NurseUser);
        var own = await _s.H.Get<IOutboxService>().ListClinicianMessages(_s.Nurse.Id, new OutboxFilterModel { Channel = NotificationChannelConstants.Sms });
        var item = Assert.Single(own.Items);
        var full = await _s.H.Get<IOutboxService>().GetClinicianMessage(_s.Nurse.Id, item.OutboxMessageId);
        Assert.Contains("General Hospital", full.BodyText);
        await Assert.ThrowsAsync<ForbiddenException>(() => _s.H.Get<IOutboxService>().ListClinicianMessages(other.Id, new OutboxFilterModel()));

        _s.As(otherUser);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _s.H.Get<IOutboxService>().GetClinicianMessage(other.Id, item.OutboxMessageId));

        _s.As(_s.Scheduler);
        Assert.Equal(item.OutboxMessageId, (await _s.H.Get<IOutboxService>().GetMessage(item.OutboxMessageId)).OutboxMessageId);
    }

    [Fact]
    public void Html_EncodesMergeValues_SoANameCannotInjectMarkup()
    {
        var html = TemplateRenderer.Render("<p>{{name}}</p>", new Dictionary<string, string> { ["name"] = "<script>x</script> & Co" }, html: true);
        Assert.Equal("<p>&lt;script&gt;x&lt;/script&gt; &amp; Co</p>", html);
    }

    [Fact]
    public void FitSms_KeepsTheLink_AndTheLimit()
    {
        var link = "http://localhost:5734/s/aB3dE9xK";
        var fitted = TemplateRenderer.FitSms(new string('a', 200) + " " + link, link);
        Assert.True(fitted.Length <= 160);
        Assert.EndsWith(link, fitted);
        Assert.Contains("… ", fitted);
    }

    [Theory]
    [InlineData("2026-10-14T03:00:00Z", "2026-10-14T13:00:00Z")] // 10 pm in Chicago on the 13th: held to 8 am on the 14th
    [InlineData("2026-10-14T18:00:00Z", null)]
    public void QuietHours_ReleaseAt(string now, string? expected)
    {
        var release = QuietHours.ReleaseAt(DateTime.Parse(now, null, System.Globalization.DateTimeStyles.AdjustToUniversal), "America/Chicago", 21, 8);
        Assert.Equal(expected is null ? null : DateTime.Parse(expected, null, System.Globalization.DateTimeStyles.AdjustToUniversal), release);
    }
}
