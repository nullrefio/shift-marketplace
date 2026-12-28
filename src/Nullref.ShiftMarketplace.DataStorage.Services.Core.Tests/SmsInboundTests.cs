using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SmsInbound.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SmsInbound.Services;
using Nullref.ShiftMarketplace.Integrations.Notifications.Services;
using Nullref.ShiftMarketplace.Integrations.Notifications.Templates;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Text consent, the keywords and reply-to-claim.</summary>
public class SmsInboundTests : IDisposable
{
    private const string CaseyPhone = "+14695550123";
    private readonly Scenario _s = new();

    public SmsInboundTests()
    {
        // 18:00 UTC is 1 pm in Chicago: outside quiet hours.
        _s.H.Clock.Set(new DateTime(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc));
        var settings = _s.H.Get<NotificationSettings>();
        settings.EmailEnabled = true;
        settings.SmsEnabled = true;
        settings.PushEnabled = true;
        _s.Nurse.Phone = CaseyPhone;
        _s.Nurse.SmsOptedIn = true;
        _s.Context.SaveChanges();
    }

    public void Dispose() => _s.Dispose();

    private async Task<SmsInboundResultModel> Inbound(string from, string body, string? messageId = null)
    {
        _s.H.SignOut(); // the webhook has no account
        return await _s.H.Get<ISmsInboundService>().Receive(new CreateInboundSmsModel { From = from, To = "+12125550100", Body = body, MessageId = messageId ?? $"m-{Guid.NewGuid():N}" });
    }

    private Task<List<NotificationOutbox>> Texts(Guid clinicianId)
        => _s.Context.NotificationOutbox.AsNoTracking().Where(x => x.ClinicianId == clinicianId && x.Channel == NotificationChannelConstants.Sms).OrderBy(x => x.QueuedTimestamp).ToListAsync();

    private (Clinician Clinician, AppUser User) SecondNurse()
    {
        var (clinician, user) = _s.AddNurse("Dana", "Brooks");
        clinician.Phone = "(972) 555-0188";
        clinician.SmsOptedIn = true;
        _s.Context.SaveChanges();
        return (clinician, user);
    }

    [Fact]
    public async Task Stop_OptsOut_ConfirmsOnce_AndBlocksLaterTexts()
    {
        var first = await Inbound(CaseyPhone, "stop");

        Assert.Equal("STOP", first.Keyword);
        Assert.Contains("opted out", first.Reply);
        Assert.False((await _s.Context.Clinician.AsNoTracking().SingleAsync(x => x.Id == _s.Nurse.Id)).SmsOptedIn);
        var consent = Assert.Single(await _s.Context.ContactConsent.AsNoTracking().Where(x => x.ClinicianId == _s.Nurse.Id).ToListAsync());
        Assert.False(consent.Granted);
        Assert.Equal(ConsentSourceConstants.Keyword, consent.Source);

        var second = await Inbound(CaseyPhone, "STOP");
        Assert.Null(second.Reply); // confirmed once
        Assert.Equal("Already opted out", second.Outcome);

        await _s.PostShift();
        var texts = await Texts(_s.Nurse.Id);
        Assert.Single(texts); // only the one confirmation; no offer text
        Assert.Equal(NotificationKindConstants.SmsReply, texts[0].Kind);
        var skipped = await _s.Context.NotificationLog.AsNoTracking().SingleAsync(x => x.ClinicianId == _s.Nurse.Id && x.Channel == NotificationChannelConstants.Sms && x.Kind == NotificationKindConstants.ShiftOffered);
        Assert.Equal(NotificationStatusConstants.Skipped, skipped.Status);
        Assert.Equal("No text consent", skipped.Reason);
    }

    [Theory]
    [InlineData("UNSUBSCRIBE")]
    [InlineData("  Stop. ")]
    public async Task OtherWaysToSayStop_Work(string body)
        => Assert.Equal("Opted out", (await Inbound(CaseyPhone, body)).Outcome);

    [Fact]
    public async Task Start_OptsBackIn_AndTextsResume()
    {
        await Inbound(CaseyPhone, "STOP");

        var result = await Inbound(CaseyPhone, "START");

        Assert.Equal("Opted in", result.Outcome);
        Assert.True((await _s.Context.Clinician.AsNoTracking().SingleAsync(x => x.Id == _s.Nurse.Id)).SmsOptedIn);
        Assert.Equal([false, true], (await _s.Context.ContactConsent.AsNoTracking().Where(x => x.ClinicianId == _s.Nurse.Id).OrderBy(x => x.RecordedTimestamp).ThenBy(x => x.Granted).ToListAsync()).Select(x => x.Granted));

        await _s.PostShift();
        Assert.Contains(await Texts(_s.Nurse.Id), x => x.Kind == NotificationKindConstants.ShiftOffered);
    }

    [Fact]
    public async Task Help_ExplainsTheKeywords()
    {
        var result = await Inbound(CaseyPhone, "help");
        Assert.Contains("STOP", result.Reply);
        Assert.Contains("YES", result.Reply);
    }

    [Fact]
    public async Task AnOfferText_EndsWithHowToReply_ByClaimMode()
    {
        await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        await _s.PostShift(start: new NodaTime.LocalDateTime(2026, 10, 21, 7, 0), end: new NodaTime.LocalDateTime(2026, 10, 21, 19, 0), claimMode: ClaimModeConstants.Request);

        var offers = (await Texts(_s.Nurse.Id)).Where(x => x.Kind == NotificationKindConstants.ShiftOffered).ToList();

        Assert.Equal(2, offers.Count);
        Assert.EndsWith("Reply YES to book", offers[0].BodyText);
        Assert.EndsWith("Reply YES to request", offers[1].BodyText);
        Assert.All(offers, x => Assert.True(x.BodyText.Length <= 160));
    }

    [Fact]
    public async Task Yes_OnAnInstantBookOffer_Books_WithTheNormalClaim_AndSendsItsConfirmation()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);

        var result = await Inbound(CaseyPhone, "Y");

        Assert.Equal("Booked", result.Outcome);
        Assert.Null(result.Reply); // the booking's own confirmation text is the answer
        var booking = await _s.Context.Booking.AsNoTracking().SingleAsync(x => x.ShiftId == shiftId);
        Assert.Equal(_s.Nurse.Id, booking.ClinicianId);
        Assert.Contains(await Texts(_s.Nurse.Id), x => x.Kind == NotificationKindConstants.ClaimConfirmed);
        Assert.Contains(await _s.Context.AuditEvent.AsNoTracking().ToListAsync(), x => x.Action == "ClaimBookingCommand" && x.EntityId == booking.Id);
    }

    [Fact]
    public async Task ASecondYes_OnATakenShift_GetsTheJustTakenReply()
    {
        var (dana, _) = SecondNurse();
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);

        await Inbound(CaseyPhone, "YES");
        var late = await Inbound("972-555-0188", "YES");

        Assert.Equal("Shift just taken", late.Outcome);
        Assert.Contains("just taken", late.Reply);
        Assert.Equal(1, await _s.Context.Booking.AsNoTracking().CountAsync(x => x.ShiftId == shiftId));
        Assert.Contains(await Texts(dana.Id), x => x.Kind == NotificationKindConstants.SmsReply && x.BodyText.Contains("just taken"));
    }

    [Fact]
    public async Task YesTwice_FromTheSameClinician_SaysAlreadyBooked()
    {
        await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        await Inbound(CaseyPhone, "YES");

        var again = await Inbound(CaseyPhone, "YES");

        Assert.Equal("Already booked", again.Outcome);
    }

    [Fact]
    public async Task Yes_OnARequestModeOffer_AsksForTheShift()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.Request);

        var result = await Inbound(CaseyPhone, "YES");

        Assert.Equal("Requested", result.Outcome);
        Assert.StartsWith("Requested:", result.Reply);
        var request = await _s.Context.ShiftRequest.AsNoTracking().SingleAsync(x => x.ShiftId == shiftId);
        Assert.Equal(_s.Nurse.Id, request.ClinicianId);
        Assert.Equal(ShiftRequestStatusConstants.Pending, request.Status);
        Assert.Empty(await _s.Context.Booking.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task Yes_WithAShortLinkCode_BooksThatShift_NotTheLastOffer()
    {
        var older = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        await _s.PostShift(start: new NodaTime.LocalDateTime(2026, 10, 21, 7, 0), end: new NodaTime.LocalDateTime(2026, 10, 21, 19, 0));
        var code = (await _s.Context.ShortLink.AsNoTracking().SingleAsync(x => x.ShiftId == older)).Code;

        var result = await Inbound(CaseyPhone, $"yes {code}");

        Assert.Equal("Booked", result.Outcome);
        Assert.Equal(older, (await _s.Context.Booking.AsNoTracking().SingleAsync()).ShiftId);
        Assert.Equal("Unknown code", (await Inbound(CaseyPhone, "YES zzzzzzzz")).Outcome);
    }

    [Fact]
    public async Task Yes_FromAnUnknownNumber_DoesNothing_ButIsLogged()
    {
        await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        var outboxBefore = await _s.Context.NotificationOutbox.AsNoTracking().CountAsync();

        var result = await Inbound("+13125550999", "YES", "m-unknown");

        Assert.Null(result.Reply);
        Assert.Contains("Unknown number", result.Outcome);
        Assert.Empty(await _s.Context.Booking.AsNoTracking().ToListAsync());
        Assert.Equal(outboxBefore, await _s.Context.NotificationOutbox.AsNoTracking().CountAsync());
        var logged = await _s.Context.SmsInbound.AsNoTracking().SingleAsync(x => x.ProviderMessageId == "m-unknown");
        Assert.Null(logged.ClinicianId);
        Assert.Equal("YES", logged.Body);
    }

    [Fact]
    public async Task APhoneNumber_IsMatchedHoweverItIsWritten()
    {
        var result = await Inbound("(469) 555-0123", "HELP");
        Assert.Equal("HELP", result.Keyword);
        Assert.NotNull(result.Reply);
    }

    [Fact]
    public async Task ThePlainWordsNo_AndSomethingElse_DoNotBook()
    {
        await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);

        Assert.Equal("Declined the offer", (await Inbound(CaseyPhone, "no")).Outcome);
        Assert.Equal("Not understood", (await Inbound(CaseyPhone, "what time is it")).Outcome);
        Assert.Empty(await _s.Context.Booking.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task AMessageThePostedTwice_IsActedOnOnce()
    {
        var first = await Inbound(CaseyPhone, "STOP", "m-dup");
        var second = await Inbound(CaseyPhone, "STOP", "m-dup");

        Assert.False(first.Duplicate);
        Assert.True(second.Duplicate);
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first.Reply, second.Reply);
        Assert.Single(await _s.Context.ContactConsent.AsNoTracking().ToListAsync());
        Assert.Single(await _s.Context.SmsInbound.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task AnOptedOutClinician_CannotBookByText()
    {
        await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        await Inbound(CaseyPhone, "STOP");

        var result = await Inbound(CaseyPhone, "YES");

        Assert.Equal("Not opted in", result.Outcome);
        Assert.Empty(await _s.Context.Booking.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task ACliniciansOwnText_SetsAsideQuietHours_ForTheAnswer()
    {
        _s.H.Clock.Set(new DateTime(2026, 10, 14, 4, 0, 0, DateTimeKind.Utc)); // 11 pm in Chicago
        await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        Assert.NotNull((await Texts(_s.Nurse.Id)).Single(x => x.Kind == NotificationKindConstants.ShiftOffered).NotBeforeTimestamp); // held overnight

        await Inbound(CaseyPhone, "YES");

        var confirmation = (await Texts(_s.Nurse.Id)).Single(x => x.Kind == NotificationKindConstants.ClaimConfirmed);
        Assert.Null(confirmation.NotBeforeTimestamp);
    }

    [Fact]
    public void FitSms_KeepsTheLink_AndWhatFollowsIt()
    {
        const string link = "https://shiftmarketplace.cc/s/aB3dE9xK";
        var fitted = TemplateRenderer.FitSms(new string('a', 200) + " " + link + " Reply YES to book", link);

        Assert.True(fitted.Length <= 160);
        Assert.EndsWith(link + " Reply YES to book", fitted);
    }

    // ---- Consent in the app ----

    [Fact]
    public async Task TheClinician_TurnsTextsOn_WithANumberAndTheCurrentWording_AndItIsRecorded()
    {
        _s.Nurse.SmsOptedIn = false;
        _s.Nurse.Phone = null;
        await _s.Context.SaveChangesAsync();
        _s.As(_s.NurseUser);

        var model = await _s.H.Get<IConsentService>().SaveSms(_s.Nurse.Id, new SaveSmsConsentModel { OptIn = true, Phone = "(469) 555-0199", DisclosureVersion = ConsentDisclosure.Version });

        Assert.True(model.OptedIn);
        Assert.Equal("+14695550199", model.Phone);
        Assert.Equal(ConsentDisclosure.Version, model.AgreedVersion);
        var row = Assert.Single(model.History);
        Assert.True(row.Granted);
        Assert.Equal(ConsentSourceConstants.App, row.Source);
        Assert.Equal("+14695550199", (await _s.Context.Clinician.AsNoTracking().SingleAsync(x => x.Id == _s.Nurse.Id)).Phone);
    }

    [Fact]
    public async Task TurningTextsOn_NeedsAValidNumber_AndTheWordingTheyWereShown()
    {
        _s.As(_s.NurseUser);
        var service = _s.H.Get<IConsentService>();

        await Assert.ThrowsAsync<RequestValidationException>(() => service.SaveSms(_s.Nurse.Id, new SaveSmsConsentModel { OptIn = true, Phone = "12", DisclosureVersion = ConsentDisclosure.Version }));
        await Assert.ThrowsAsync<RequestValidationException>(() => service.SaveSms(_s.Nurse.Id, new SaveSmsConsentModel { OptIn = true, Phone = CaseyPhone }));
        await Assert.ThrowsAsync<RequestValidationException>(() => service.SaveSms(_s.Nurse.Id, new SaveSmsConsentModel { OptIn = true, Phone = "(469) 555-0150", DisclosureVersion = "an-older-wording" }));
    }

    [Fact]
    public async Task TheClinician_TurnsTextsOff_AndTheHistoryShowsBoth()
    {
        _s.Nurse.SmsOptedIn = false;
        await _s.Context.SaveChangesAsync();
        _s.As(_s.NurseUser);
        var service = _s.H.Get<IConsentService>();
        await service.SaveSms(_s.Nurse.Id, new SaveSmsConsentModel { OptIn = true, Phone = CaseyPhone, DisclosureVersion = ConsentDisclosure.Version });
        _s.H.Clock.Set(new DateTime(2026, 10, 14, 19, 0, 0, DateTimeKind.Utc));

        var model = await service.SaveSms(_s.Nurse.Id, new SaveSmsConsentModel { OptIn = false });

        Assert.False(model.OptedIn);
        Assert.Null(model.AgreedVersion);
        Assert.Equal([false, true], model.History.Select(x => x.Granted));
    }

    [Fact]
    public async Task Staff_CanReadConsent_ButNotSetIt_AndAnotherClinicianCanDoNeither()
    {
        var service = _s.H.Get<IConsentService>();
        var body = new SaveSmsConsentModel { OptIn = false };

        _s.As(_s.Admin);
        Assert.Equal(_s.Nurse.Id, (await service.GetSms(_s.Nurse.Id)).ClinicianId);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.SaveSms(_s.Nurse.Id, body));

        _s.As(SecondNurse().User);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetSms(_s.Nurse.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => service.SaveSms(_s.Nurse.Id, body));
    }

    [Fact]
    public void PhoneNumbers_AreKeptInOneShape()
    {
        Assert.Equal("+12125550124", PhoneNumbers.Normalize("(212) 555-0124"));
        Assert.Equal("+12125550124", PhoneNumbers.Normalize("1-212-555-0124"));
        Assert.Equal("+442071838750", PhoneNumbers.Normalize("+44 20 7183 8750"));
        Assert.Null(PhoneNumbers.Normalize("555-0124"));
        Assert.True(PhoneNumbers.Same("(212) 555-0124", "+12125550124"));
        Assert.False(PhoneNumbers.Same("(212) 555-0124", "+12125550125"));
    }
}
