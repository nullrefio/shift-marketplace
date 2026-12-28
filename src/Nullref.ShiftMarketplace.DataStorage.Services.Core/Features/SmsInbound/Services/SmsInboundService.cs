using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SmsInbound.Models;
using Nullref.ShiftMarketplace.Integrations.Notifications;
using Nullref.ShiftMarketplace.Integrations.Notifications.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SmsInbound.Services;

public interface ISmsInboundService
{
    /// <summary>
    /// Acts on a text a clinician sent. The caller is the webhook, which has no account: the controller has checked the shared secret,
    /// and the service finds the clinician by phone number. A number no clinician has is logged and nothing else happens.
    /// </summary>
    [CommandMethod("Receive")]
    Task<SmsInboundResultModel> Receive(CreateInboundSmsModel model);
}

/// <summary>
/// Reply-to-claim and the text keywords. STOP / UNSUBSCRIBE opt out (confirmed once), START opts back in, HELP
/// explains, YES or Y books (instant-book) or requests (request mode) the shift the last offer was for, or the one whose short-link code
/// follows the YES, through the same <c>Claim</c>/<c>Request</c> a tap in the app uses, so eligibility runs again. NO does nothing.
/// Idempotent on the provider's message id.
/// </summary>
[ScopedLifetime]
public class SmsInboundService : ServiceBase, ISmsInboundService
{
    private static readonly string[] s_stop = ["STOP", "STOPALL", "UNSUBSCRIBE", "CANCEL", "END", "QUIT"];
    private static readonly string[] s_start = ["START", "UNSTOP", "SUBSCRIBE"];
    private static readonly string[] s_yes = ["YES", "Y"];
    private static readonly string[] s_no = ["NO", "N"];

    private readonly IBookingService _booking;
    private readonly IConsentRecorder _consent;
    private readonly ISmsTransport _transport;
    private readonly TransportSettings _transports;
    private readonly IAuditRecorder _audit;

    public SmsInboundService(
        IServiceConfiguration serviceConfiguration,
        IBookingService booking,
        IConsentRecorder consent,
        ISmsTransport transport,
        TransportSettings transports,
        IAuditRecorder audit)
        : base(serviceConfiguration)
    {
        _booking = booking.ThrowIfArgumentNull();
        _consent = consent.ThrowIfArgumentNull();
        _transport = transport.ThrowIfArgumentNull();
        _transports = transports.ThrowIfArgumentNull();
        _audit = audit.ThrowIfArgumentNull();
    }

    public async Task<SmsInboundResultModel> Receive(CreateInboundSmsModel model)
    {
        model.Validate();

        var seen = await _context.SmsInbound.AsNoTracking().FirstOrDefaultAsync(x => x.ProviderMessageId == model.MessageId);
        if (seen is not null)
        {
            var reply = seen.ReplyOutboxId is null ? null : await _context.NotificationOutbox.AsNoTracking().Where(x => x.Id == seen.ReplyOutboxId).Select(x => x.BodyText).FirstOrDefaultAsync();
            return Result(seen, reply, duplicate: true);
        }

        var body = (model.Body ?? string.Empty).Trim();
        var tokens = body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var word = tokens.Length == 0 ? string.Empty : new string(tokens[0].Where(char.IsLetter).ToArray()).ToUpperInvariant();

        var row = new DbEntity.SmsInbound
        {
            ProviderMessageId = model.MessageId,
            FromPhone = model.From,
            ToPhone = model.To,
            Body = body,
            ReceivedTimestamp = _dateService.CurrentDate,
            Keyword = Keyword(word),
        };

        var clinician = await FindClinician(model.From);
        if (clinician is null)
        {
            row.Outcome = "Unknown number: no clinician has this number, nothing was done";
            return await Record(row) ?? Result(row, null, duplicate: false);
        }

        row.ClinicianId = clinician.Id;
        row.Outcome = "Received";

        // Saved before anything is done about it: the clinician's own text opens a conversation, and the answer (a booking's
        // confirmation, say) is sent in it, outside quiet hours. The provider's unique message id also stops a parallel duplicate here.
        var duplicate = await Record(row);
        if (duplicate is not null)
            return duplicate;

        string? replyText;
        switch (row.Keyword)
        {
            case "STOP":
                (replyText, row.Outcome) = await Stop(clinician);
                break;
            case "START":
                (replyText, row.Outcome) = await Start(clinician);
                break;
            case "HELP":
                replyText = "Shift Marketplace: shift offers by text. Reply YES to book the last shift we offered, STOP to opt out. Message and data rates may apply.";
                row.Outcome = "Sent help";
                break;
            case "NO":
                replyText = "No problem. We won't book it.";
                row.Outcome = "Declined the offer";
                break;
            case "YES":
                (replyText, row.Outcome) = await Yes(clinician, tokens.Skip(1).FirstOrDefault(), row);
                break;
            default:
                replyText = "Sorry, we didn't understand that. Reply YES to book your last offered shift, HELP for help or STOP to opt out.";
                row.Outcome = "Not understood";
                break;
        }

        return await Finish(row, replyText, clinician);
    }

    private static string Keyword(string word)
        => s_stop.Contains(word) ? "STOP" : s_start.Contains(word) ? "START" : word is "HELP" or "INFO" ? "HELP" : s_yes.Contains(word) ? "YES" : s_no.Contains(word) ? "NO" : "UNKNOWN";

    /// <summary>The clinician whose number this is: the same last ten digits, and only when exactly one clinician has it.</summary>
    private async Task<DbEntity.Clinician?> FindClinician(string from)
    {
        var tail = PhoneNumbers.Tail(from);
        if (tail.Length < 7) return null;

        // The columns compare case-insensitively, which PostgreSQL cannot combine with LIKE, so the numbers are matched here: only id and phone are read.
        var phones = await _context.Clinician.AsNoTracking().Where(x => x.Phone != null).Select(x => new { x.Id, x.Phone }).ToListAsync();
        var ids = phones.Where(x => PhoneNumbers.Same(x.Phone, from)).Select(x => x.Id).ToList();
        var matches = ids.Count == 1 ? await _context.Clinician.Where(x => x.Id == ids[0]).ToListAsync() : [];
        return matches.Count == 1 ? matches[0] : null;
    }

    private async Task<(string? Reply, string Outcome)> Stop(DbEntity.Clinician clinician)
    {
        if (!clinician.SmsOptedIn)
            return (null, "Already opted out");

        await _consent.Record(clinician, granted: false, clinician.Phone ?? string.Empty, ConsentSourceConstants.Keyword);
        return ("You're opted out of Shift Marketplace texts and won't get any more. Reply START to opt back in.", "Opted out");
    }

    private async Task<(string? Reply, string Outcome)> Start(DbEntity.Clinician clinician)
    {
        if (clinician.SmsOptedIn)
            return ("You're already opted in to Shift Marketplace texts. Reply STOP to opt out or HELP for help.", "Already opted in");

        await _consent.Record(clinician, granted: true, clinician.Phone ?? string.Empty, ConsentSourceConstants.Keyword);
        return ("You're opted in to Shift Marketplace texts. Message frequency varies. Message and data rates may apply. Reply STOP to opt out or HELP for help.", "Opted in");
    }

    private async Task<(string? Reply, string Outcome)> Yes(DbEntity.Clinician clinician, string? code, DbEntity.SmsInbound row)
    {
        if (!clinician.SmsOptedIn)
            return ("You're opted out of Shift Marketplace texts. Reply START to turn them back on.", "Not opted in");
        if (clinician.AppUserId is null)
            return ("Sign in to Shift Marketplace to book shifts. We can't book them by text for you yet.", "No account");

        var shiftId = await ShiftFor(clinician.Id, code);
        if (shiftId is null)
            return (code is null ? "We have no recent shift offer for you. Open Shift Marketplace to see what's available." : "We couldn't find a shift for that code. Reply YES on its own to book the last one we offered.",
                code is null ? "No recent offer" : "Unknown code");
        row.ShiftId = shiftId;

        var shift = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstAsync(x => x.Id == shiftId);
        var label = $"{shift.Facility.Name}, {NotificationTemplates.WhenShort(shift)}";

        if (await _context.Booking.AsNoTracking().Active().AnyAsync(x => x.ShiftId == shiftId && x.ClinicianId == clinician.Id))
            return ($"You're already booked at {label}.", "Already booked");

        // From here the clinician is the caller: Claim and Request read the account from the request's user context, as they do for a tap in the app.
        _userContextService.UserId = clinician.AppUserId.Value;
        try
        {
            if (shift.ClaimMode == ClaimModeConstants.InstantBook)
            {
                var booking = await _booking.Claim(shift.Id);
                await _audit.Record(new AuditEntry("ClaimBookingCommand", "Booking", booking.BookingId, shift.FacilityId, "Claim booking by text reply"));
                // The booking sends its own confirmation text; a second one would only repeat it.
                return (null, "Booked");
            }

            await _booking.Request(shift.Id, new RequestShiftModel { Note = "Asked by text" });
            return ($"Requested: {label}. We'll text you when the facility decides.", "Requested");
        }
        catch (EntityExistsException)
        {
            _context.ChangeTracker.Clear();
            var asked = shift.ClaimMode == ClaimModeConstants.Request
                && await _context.ShiftRequest.AsNoTracking().AnyAsync(x => x.ShiftId == shift.Id && x.ClinicianId == clinician.Id && x.Status == ShiftRequestStatusConstants.Pending);
            return asked ? ($"You've already asked for {label}. We'll text you when the facility decides.", "Already requested")
                : ($"Sorry, {label} was just taken.", "Shift just taken");
        }
        catch (RequestValidationException)
        {
            _context.ChangeTracker.Clear();
            return ($"You can't take {label} right now. Open Shift Marketplace to see why.", "Not eligible");
        }
        catch (ForbiddenException)
        {
            _context.ChangeTracker.Clear();
            return ("Sign in to Shift Marketplace to book this shift.", "Not allowed");
        }
    }

    /// <summary>The shift a YES is about: the short-link code after it, else the shift of the last offer text we sent.</summary>
    private async Task<Guid?> ShiftFor(Guid clinicianId, string? code)
    {
        if (!string.IsNullOrWhiteSpace(code))
            return await _context.ShortLink.AsNoTracking().Where(x => x.Code == code).Select(x => (Guid?)x.ShiftId).FirstOrDefaultAsync();

        return await _context.NotificationLog.AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId && x.Channel == NotificationChannelConstants.Sms && x.ShiftId != null
                && (x.Kind == NotificationKindConstants.ShiftOffered || x.Kind == NotificationKindConstants.ShiftReopened)
                && (x.Status == NotificationStatusConstants.Queued || x.Status == NotificationStatusConstants.Sent || x.Status == NotificationStatusConstants.Delivered))
            .OrderByDescending(x => x.SentTimestamp)
            .Select(x => x.ShiftId)
            .FirstOrDefaultAsync();
    }

    /// <summary>Sends the reply (when there is one) and saves the inbound row with it.</summary>
    private async Task<SmsInboundResultModel> Finish(DbEntity.SmsInbound row, string? replyText, DbEntity.Clinician? clinician = null)
    {
        if (replyText is not null && clinician?.Phone is not null && _transports.Sms == TransportSettings.Simulated)
        {
            var request = new NotificationRequest(NotificationKindConstants.SmsReply, clinician.Id, clinician.AppUserId, row.ShiftId,
                $"{clinician.FirstName} {clinician.LastName}", clinician.Email, "Text reply", replyText);
            var sent = await _transport.Send(new OutboundMessage(request, NotificationChannelConstants.Sms, clinician.Phone, null, replyText, null, "SmsReply", null));
            row.ReplyOutboxId = sent.OutboxId;
        }

        _context.SmsInbound.Update(row);
        await _context.SaveChangesAsync();
        return Result(row, replyText, duplicate: false);
    }

    /// <summary>Saves the inbound row. When the provider's message id is already there (a parallel post), returns the earlier result instead.</summary>
    private async Task<SmsInboundResultModel?> Record(DbEntity.SmsInbound row)
    {
        _context.AddItem(row);
        try
        {
            await _context.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException)
        {
            _context.ChangeTracker.Clear();
            var seen = await _context.SmsInbound.AsNoTracking().FirstOrDefaultAsync(x => x.ProviderMessageId == row.ProviderMessageId);
            if (seen is null) throw;
            return Result(seen, null, duplicate: true);
        }
    }

    private static SmsInboundResultModel Result(DbEntity.SmsInbound row, string? reply, bool duplicate)
        => new() { Id = row.Id, Keyword = row.Keyword, Outcome = row.Outcome, Reply = reply, Duplicate = duplicate };
}
