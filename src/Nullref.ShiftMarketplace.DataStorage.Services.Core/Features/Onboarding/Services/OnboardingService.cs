using Microsoft.EntityFrameworkCore;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Onboarding.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Onboarding.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Onboarding.Services;

public interface IOnboardingService
{
    [QueryMethod]
    Task<OnboardingModel> Get(Guid clinicianId);

    [CommandMethod("SaveProfile")]
    Task<OnboardingModel> SaveProfile(Guid clinicianId, SaveOnboardingProfileModel model);

    /// <summary>Marks the clinician onboarded once the required steps are done.</summary>
    [CommandMethod]
    Task<OnboardingModel> Complete(Guid clinicianId);
}

/// <summary>
/// First sign-in setup for a clinician. Required: profile, unit experience, and at least one credential (an upload or a
/// credential already on file). Optional: availability and text messages. Each step reuses the screen that already owns the data; this service only
/// reports which are done and stamps <c>OnboardedTimestamp</c>. The profile step is the clinician's own edit of their contact and home details.
/// </summary>
[ScopedLifetime]
public class OnboardingService : ServiceBase, IOnboardingService
{
    public OnboardingService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<OnboardingModel> Get(Guid clinicianId)
    {
        await RequireClinicianAccess(clinicianId, write: false);
        return await Load(clinicianId);
    }

    public async Task<OnboardingModel> SaveProfile(Guid clinicianId, SaveOnboardingProfileModel model)
    {
        model.Validate();
        await RequireClinicianAccess(clinicianId, write: true);
        var clinician = await _context.Clinician.FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));

        StateCentroids.TryGet(model.HomeState, out var centroid);
        clinician.Phone = PhoneNumbers.Normalize(model.Phone);
        clinician.HomePostalCode = model.HomePostalCode;
        clinician.HomeState = model.HomeState.ToUpperInvariant();
        clinician.Discipline = model.Discipline;
        clinician.TravelRadiusMiles = model.TravelRadiusMiles;
        clinician.HomeLatitude = centroid.Lat;
        clinician.HomeLongitude = centroid.Lon;
        await _context.SaveChangesAsync();
        return await Load(clinicianId);
    }

    public async Task<OnboardingModel> Complete(Guid clinicianId)
    {
        await RequireClinicianAccess(clinicianId, write: true);
        var clinician = await _context.Clinician.FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));
        var current = await Load(clinicianId);
        if (!current.CanComplete)
            throw new RequestValidationException("Steps", "Finish the required steps first.");

        clinician.OnboardedTimestamp ??= _dateService.CurrentDate;
        await _context.SaveChangesAsync();
        return await Load(clinicianId);
    }

    private async Task<OnboardingModel> Load(Guid clinicianId)
    {
        var c = await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));
        var profile = !string.IsNullOrEmpty(c.Phone) && !string.IsNullOrEmpty(c.HomePostalCode) && !string.IsNullOrEmpty(c.HomeState) && c.Discipline != DisciplineConstants.Unknown;
        var units = await _context.ClinicianUnitExperience.AsNoTracking().AnyAsync(x => x.ClinicianId == clinicianId);
        var availability = await _context.ClinicianAvailability.AsNoTracking().AnyAsync(x => x.ClinicianId == clinicianId);
        var texts = await _context.ContactConsent.AsNoTracking().AnyAsync(x => x.ClinicianId == clinicianId);
        var credentials = await _context.CredentialDocument.AsNoTracking().AnyAsync(x => x.ClinicianId == clinicianId)
            || await _context.ClinicianCredentialSnapshot.AsNoTracking().AnyAsync(x => x.ClinicianId == clinicianId);

        var steps = new List<OnboardingStepModel>
        {
            new() { Key = "profile", Required = true, Done = profile },
            new() { Key = "units", Required = true, Done = units },
            new() { Key = "availability", Required = false, Done = availability },
            new() { Key = "texts", Required = false, Done = texts },
            new() { Key = "credentials", Required = true, Done = credentials },
        };
        return new OnboardingModel
        {
            ClinicianId = clinicianId,
            OnboardedUtc = c.OnboardedTimestamp is null ? null : DateTime.SpecifyKind(c.OnboardedTimestamp.Value, DateTimeKind.Utc),
            CanComplete = steps.All(x => !x.Required || x.Done),
            Steps = steps,
        };
    }
}
