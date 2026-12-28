using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Services;

/// <summary>Adds a consent row and moves the clinician's current state with it. Does not save: the caller saves, in one round trip with its own change.</summary>
public interface IConsentRecorder
{
    Task Record(DbEntity.Clinician clinician, bool granted, string phone, ConsentSourceConstants source);
}

[ScopedLifetime]
public class ConsentRecorder : IConsentRecorder
{
    private readonly DataContext _context;
    private readonly IDateService _dateService;

    public ConsentRecorder(DataContext context, IDateService dateService)
    {
        _context = context.ThrowIfArgumentNull();
        _dateService = dateService.ThrowIfArgumentNull();
    }

    public Task Record(DbEntity.Clinician clinician, bool granted, string phone, ConsentSourceConstants source)
    {
        _context.AddItem(new DbEntity.ContactConsent
        {
            ClinicianId = clinician.Id,
            Channel = NotificationChannelConstants.Sms,
            Granted = granted,
            DisclosureVersion = ConsentDisclosure.Version,
            Phone = phone,
            Source = source,
            RecordedTimestamp = _dateService.CurrentDate,
        });
        clinician.SmsOptedIn = granted;
        if (granted) clinician.Phone = phone;
        return Task.CompletedTask;
    }
}
