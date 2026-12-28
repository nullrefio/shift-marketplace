using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Services;

/// <summary>
/// Fans a newly open (or re-opened) shift out to the clinicians who are eligible for it. Internal to the service layer:
/// no controller calls it, so the method carries no CQRS attribute.
/// </summary>
public interface IShiftOfferService
{
    /// <summary>Notifies every eligible clinician, favourites first, then nearest (optionally leaving one out, e.g. the clinician who just cancelled). Returns how many were considered. Never throws.</summary>
    Task<int> NotifyEligibleClinicians(Guid shiftId, Guid? excludeClinicianId = null);
}

/// <summary>
/// Runs inline after a shift is posted in this proof of concept (a queued worker is the production shape; recorded as a gap). The
/// notification service applies the kill switches and the daily throttle; every send, skipped or not, lands in <c>notification_log</c>.
/// </summary>
[ScopedLifetime]
public class ShiftOfferService : ServiceBase, IShiftOfferService
{
    private readonly IEligibilityService _eligibility;
    private readonly INotificationService _notifications;
    private readonly IEscalationEngine _escalation;

    public ShiftOfferService(IServiceConfiguration serviceConfiguration, IEligibilityService eligibility, INotificationService notifications, IEscalationEngine escalation)
        : base(serviceConfiguration)
    {
        _eligibility = eligibility.ThrowIfArgumentNull();
        _notifications = notifications.ThrowIfArgumentNull();
        _escalation = escalation.ThrowIfArgumentNull();
    }

    public async Task<int> NotifyEligibleClinicians(Guid shiftId, Guid? excludeClinicianId = null)
    {
        try
        {
            var shift = await _context.Shift.AsNoTracking().WithFacilityAndUnit().FirstOrDefaultAsync(x => x.Id == shiftId);
            if (shift is null || shift.Status != ShiftStatusConstants.Open)
                return 0;

            var candidates = await _context.Clinician.AsNoTracking()
                .Where(x => x.IsActive && x.Discipline == shift.Discipline && x.Id != excludeClinicianId)
                .ToListAsync();
            var results = await _eligibility.EvaluateMany(shift, candidates.Select(x => x.Id).ToList());
            var favorites = (await _context.FacilityFavorite.AsNoTracking().Where(x => x.FacilityId == shift.FacilityId).Select(x => x.ClinicianId).ToListAsync()).ToHashSet();
            var likesFacility = (await _context.ClinicianFavoriteFacility.AsNoTracking().Where(x => x.FacilityId == shift.FacilityId).Select(x => x.ClinicianId).ToListAsync()).ToHashSet();

            var ordered = candidates
                .Where(x => results[x.Id].IsEligible)
                .OrderByDescending(x => favorites.Contains(x.Id))
                .ThenByDescending(x => likesFacility.Contains(x.Id))
                .ThenBy(x => results[x.Id].DistanceMiles ?? double.MaxValue)
                .ThenBy(x => x.LastName)
                .ToList();

            // The supply behind the shift when it first went out (analytics: supply depth). Later re-offers and re-opens leave it alone.
            if (excludeClinicianId is null)
            {
                var tracked = await _context.Shift.FirstAsync(x => x.Id == shiftId);
                if (tracked.EligibleCountAtPost is null)
                {
                    tracked.EligibleCountAtPost = ordered.Count;
                    await _context.SaveChangesAsync();
                }
            }

            // A facility with an escalation plan reaches its audience step by step (favourites first, the rest as the plan says), starting now.
            // A re-offer after a cancellation (someone is excluded) is urgent and still goes to everyone eligible.
            if (excludeClinicianId is null && await _escalation.IsEnabled(shift.FacilityId))
            {
                await _escalation.Advance(shiftId);
                return ordered.Count;
            }

            // Sequential on purpose: the daily throttle counts what earlier sends in this loop already logged.
            foreach (var clinician in ordered)
                await _notifications.Send(NotificationTemplates.Offer(clinician, shift));

            return ordered.Count;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Notifying eligible clinicians for shift {ShiftId} failed", shiftId);
            return 0;
        }
    }
}
