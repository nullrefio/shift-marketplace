using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Phone.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Phone.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SmsInbound.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SmsInbound.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Phone.Services;

public interface IPhoneService
{
    /// <summary>The clinicians who have a phone number, by name: the picker. Separate from the staff clinician list, which a demo persona may not read.</summary>
    [QueryMethod("List")]
    Task<List<PhoneClinicianModel>> List();

    [QueryMethod("Get")]
    Task<PhoneModel> Get(Guid clinicianId);

    /// <summary>Types a text on the clinician's phone: the same as the clinician texting us, so "YES" books.</summary>
    [CommandMethod("Reply")]
    Task<PhoneModel> Reply(Guid clinicianId, CreatePhoneReplyModel model);
}

/// <summary>
/// The clinician's phone as staff see it: the texts, emails and pushes the outbox holds for them, and a composer that
/// sends a text as the clinician through <see cref="ISmsInboundService"/>. Needs <c>PhonePreview</c> (Admin, Scheduler, AccountManager), or any
/// signed-in account while <c>Demo:PhonePreviewForEveryone</c> is on. A message held for the clinician's quiet hours is not shown until it is released.
/// </summary>
[ScopedLifetime]
public class PhoneService : ServiceBase, IPhoneService
{
    private const int Each = 40;

    private readonly ISmsInboundService _inbound;
    private readonly DemoSettings _demo;

    public PhoneService(IServiceConfiguration serviceConfiguration, ISmsInboundService inbound, DemoSettings demo) : base(serviceConfiguration)
    {
        _inbound = inbound.ThrowIfArgumentNull();
        _demo = demo.ThrowIfArgumentNull();
    }

    public async Task<List<PhoneClinicianModel>> List()
    {
        await RequireAccess();
        var clinicians = await _context.Clinician.AsNoTracking().Where(x => x.Phone != null && x.Phone != string.Empty)
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName).Take(500)
            .ToListAsync();
        return clinicians.Select(x => x.ToListModel()).ToList();
    }

    public async Task<PhoneModel> Get(Guid clinicianId)
    {
        await RequireAccess();
        return await Load(clinicianId);
    }

    public async Task<PhoneModel> Reply(Guid clinicianId, CreatePhoneReplyModel model)
    {
        model.Validate();
        await RequireAccess();

        var clinician = await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));
        if (string.IsNullOrWhiteSpace(clinician.Phone))
            throw new RequestValidationException(nameof(clinicianId), "This clinician has no phone number.");

        // Receive acts as the clinician (it must, to book as them); the person at the keyboard is put back afterwards, so the audit event names them.
        var caller = _userContextService.UserId;
        try
        {
            await _inbound.Receive(new CreateInboundSmsModel { From = clinician.Phone, To = "phone-preview", Body = model.Body, MessageId = $"phone-{Guid.NewGuid():N}" });
        }
        finally
        {
            _userContextService.UserId = caller;
        }

        return await Load(clinicianId);
    }

    private async Task RequireAccess()
    {
        var caller = await GetCaller();
        if (!RolePermissions.Has(caller.Role, PermissionConstants.PhonePreview) && !_demo.PhonePreviewForEveryone)
            throw new ForbiddenException();
    }

    private async Task<PhoneModel> Load(Guid clinicianId)
    {
        var clinician = await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));
        var now = _dateService.CurrentDate;

        IQueryable<DbEntity.NotificationOutbox> shown(NotificationChannelConstants channel) => _context.NotificationOutbox.AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId && x.Channel == channel && x.Status != NotificationStatusConstants.Failed && (x.NotBeforeTimestamp == null || x.NotBeforeTimestamp <= now))
            .OrderByDescending(x => x.QueuedTimestamp).Take(Each);

        var sent = await shown(NotificationChannelConstants.Sms).ToListAsync();
        var received = await _context.SmsInbound.AsNoTracking().Where(x => x.ClinicianId == clinicianId).OrderByDescending(x => x.ReceivedTimestamp).Take(Each).ToListAsync();
        var emails = await shown(NotificationChannelConstants.Email).ToListAsync();
        var pushes = await shown(NotificationChannelConstants.Push).ToListAsync();

        // A text held for quiet hours reads as arriving when it was released.
        var texts = sent.Select(x => x.ToTextModel())
            .Concat(received.Select(x => x.ToTextModel()))
            .OrderByDescending(x => x.Timestamp).Take(Each).OrderBy(x => x.Timestamp).ThenByDescending(x => x.FromClinician).ToList(); // at one instant, their text comes before our answer to it

        return new PhoneModel
        {
            ClinicianId = clinicianId,
            Name = $"{clinician.FirstName} {clinician.LastName}",
            Number = clinician.Phone,
            OptedIn = clinician.SmsOptedIn,
            Texts = texts,
            Emails = emails.Select(x => x.ToEmailModel()).ToList(),
            Pushes = pushes.Select(x => x.ToPushModel()).ToList(),
        };
    }
}
