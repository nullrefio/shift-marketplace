using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Services;

public interface IConsentService
{
    [QueryMethod("GetSms")]
    Task<SmsConsentModel> GetSms(Guid clinicianId);

    [CommandMethod("SaveSms")]
    Task<SmsConsentModel> SaveSms(Guid clinicianId, SaveSmsConsentModel model);
}

/// <summary>
/// Text-message consent. A clinician reads and sets their own; staff with <c>ClinicianView</c> can read it but
/// never set it, because consent is the clinician's to give. Every change adds a <c>contact_consent</c> row and, as a command, an audit event.
/// The same rows are written when a clinician replies STOP or START (see <see cref="IConsentRecorder"/>).
/// </summary>
[ScopedLifetime]
public class ConsentService : ServiceBase, IConsentService
{
    private readonly IConsentRecorder _recorder;

    public ConsentService(IServiceConfiguration serviceConfiguration, IConsentRecorder recorder) : base(serviceConfiguration)
    {
        _recorder = recorder.ThrowIfArgumentNull();
    }

    public async Task<SmsConsentModel> GetSms(Guid clinicianId)
    {
        await RequireClinicianAccess(clinicianId, write: false);
        return await Load(clinicianId);
    }

    public async Task<SmsConsentModel> SaveSms(Guid clinicianId, SaveSmsConsentModel model)
    {
        model.Validate();
        var caller = await GetCaller();
        if (caller.Role != UserRoleConstants.Clinician || await GetCallerClinicianId() != clinicianId)
            throw new ForbiddenException();

        var clinician = await _context.Clinician.FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));

        if (model.OptIn)
        {
            if (model.DisclosureVersion != ConsentDisclosure.Version)
                throw new RequestValidationException(nameof(model.DisclosureVersion), "The wording has changed. Read it again and confirm.");

            var phone = PhoneNumbers.Normalize(model.Phone)!;
            var changed = !clinician.SmsOptedIn || clinician.Phone != phone;
            if (changed)
                await _recorder.Record(clinician, granted: true, phone, ConsentSourceConstants.App);
        }
        else if (clinician.SmsOptedIn)
        {
            await _recorder.Record(clinician, granted: false, clinician.Phone ?? string.Empty, ConsentSourceConstants.App);
        }

        await _context.SaveChangesAsync();
        return await Load(clinicianId);
    }

    private async Task<SmsConsentModel> Load(Guid clinicianId)
    {
        var clinician = await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));
        var rows = await _context.ContactConsent.AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId && x.Channel == NotificationChannelConstants.Sms)
            .OrderByDescending(x => x.RecordedTimestamp)
            .ToListAsync();

        return new SmsConsentModel
        {
            ClinicianId = clinicianId,
            Phone = clinician.Phone,
            OptedIn = clinician.SmsOptedIn,
            AgreedVersion = clinician.SmsOptedIn ? rows.FirstOrDefault(x => x.Granted)?.DisclosureVersion : null,
            DisclosureVersion = ConsentDisclosure.Version,
            DisclosureText = ConsentDisclosure.Text,
            History = rows.Select(x => x.ToModel()).ToList(),
        };
    }
}
