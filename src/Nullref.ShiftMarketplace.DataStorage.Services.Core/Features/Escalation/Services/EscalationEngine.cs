using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Services;

/// <summary>Applies a facility's escalation plan to open shifts. Internal: the job and the offer service call it.</summary>
public interface IEscalationEngine
{
    /// <summary>True when the facility has an escalation plan switched on.</summary>
    Task<bool> IsEnabled(Guid facilityId);

    /// <summary>
    /// Applies every step of the shift's plan that is due and not yet applied. Returns how many it applied. Never throws. With
    /// <paramref name="recordOnly"/> the steps are written as already-happened history (their effect on the shift and their audience are real, no message
    /// is sent): used when demonstration data is loaded.
    /// </summary>
    Task<int> Advance(Guid shiftId, bool recordOnly = false);

    /// <summary>One pass over the open shifts of facilities with a plan, soonest start first. Returns how many steps it applied.</summary>
    Task<int> AdvanceOpenShifts(int maxShifts, bool recordOnly = false);
}

[ScopedLifetime]
public class EscalationEngine : ServiceBase, IEscalationEngine
{
    private readonly IEligibilityService _eligibility;
    private readonly INotificationService _notifications;
    private readonly IAuditRecorder _audit;

    public EscalationEngine(IServiceConfiguration serviceConfiguration, IEligibilityService eligibility, INotificationService notifications, IAuditRecorder audit)
        : base(serviceConfiguration)
    {
        _eligibility = eligibility.ThrowIfArgumentNull();
        _notifications = notifications.ThrowIfArgumentNull();
        _audit = audit.ThrowIfArgumentNull();
    }

    public async Task<bool> IsEnabled(Guid facilityId) => await LoadPlan(facilityId) is not null;

    /// <summary>
    /// The plan a facility's shifts follow: its own when it has one switched on; otherwise, when it has float pool members, the built-in "pool first,
    /// then the agency after the facility's wait"; otherwise none (a new shift goes to everyone eligible at once).
    /// </summary>
    private async Task<(DbEntity.FacilityEscalationPolicy Policy, List<DbEntity.FacilityEscalationStep> Steps)?> LoadPlan(Guid facilityId)
    {
        var policy = await _context.FacilityEscalationPolicy.AsNoTracking().FirstOrDefaultAsync(x => x.FacilityId == facilityId && x.IsEnabled);
        if (policy is not null)
            return (policy, await _context.FacilityEscalationStep.AsNoTracking().Where(x => x.FacilityId == facilityId).OrderBy(x => x.Position).ToListAsync());

        var today = FloatPoolRules.Today(_dateService.CurrentDate);
        if (!await _context.FloatPoolMember.AsNoTracking().AnyAsync(x => x.FacilityId == facilityId && x.ActiveFrom <= today && (x.ActiveTo == null || x.ActiveTo >= today)))
            return null;

        var wait = await _context.Facility.AsNoTracking().Where(x => x.Id == facilityId).Select(x => x.FloatPoolFirstMinutes).FirstAsync();
        return (new DbEntity.FacilityEscalationPolicy { FacilityId = facilityId, IsEnabled = true },
        [
            new DbEntity.FacilityEscalationStep { FacilityId = facilityId, Position = 1, Action = EscalationActionConstants.FloatPool, MinutesAfterPost = 0 },
            new DbEntity.FacilityEscalationStep { FacilityId = facilityId, Position = 2, Action = EscalationActionConstants.Agency, MinutesAfterPost = wait },
        ]);
    }

    public async Task<int> AdvanceOpenShifts(int maxShifts, bool recordOnly = false)
    {
        var now = _dateService.CurrentDate;
        var today = FloatPoolRules.Today(now);
        var shiftIds = await _context.Shift.AsNoTracking()
            .Where(x => x.Status == ShiftStatusConstants.Open && x.PostedTimestamp != null && x.StartTimestamp > now)
            .Where(x => _context.FacilityEscalationPolicy.Any(p => p.FacilityId == x.FacilityId && p.IsEnabled)
                || _context.FloatPoolMember.Any(m => m.FacilityId == x.FacilityId && m.ActiveFrom <= today && (m.ActiveTo == null || m.ActiveTo >= today)))
            .OrderBy(x => x.StartTimestamp)
            .Select(x => x.Id)
            .Take(maxShifts)
            .ToListAsync();

        var applied = 0;
        foreach (var id in shiftIds)
            applied += await Advance(id, recordOnly);
        return applied;
    }

    public async Task<int> Advance(Guid shiftId, bool recordOnly = false)
    {
        try
        {
            _eligibleCache = null;
            var counted = new HashSet<Guid>();
            var now = _dateService.CurrentDate;
            var shift = await _context.Shift.WithFacilityAndUnit().FirstOrDefaultAsync(x => x.Id == shiftId);
            if (shift is null || shift.Status != ShiftStatusConstants.Open || shift.PostedTimestamp is not { } posted || shift.StartTimestamp <= now)
                return 0;

            if (await LoadPlan(shift.FacilityId) is not var (policy, steps))
                return 0;

            var done = (await _context.ShiftEscalationEvent.AsNoTracking().Where(x => x.ShiftId == shiftId).Select(x => x.Action).ToListAsync()).ToHashSet();

            var applied = 0;
            foreach (var step in steps.Where(x => !done.Contains(x.Action) && EscalationSchedule.IsDue(now, posted, shift.StartTimestamp, x.MinutesAfterPost, x.MinutesBeforeStart)))
            {
                if (await Apply(shift, policy, step, now, recordOnly, counted))
                    applied++;
                else
                    break; // another run applied this step first; its shift state is newer than ours, so stop and let the next run continue
            }

            return applied;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Escalating shift {ShiftId} failed", shiftId);
            return 0;
        }
    }

    private async Task<bool> Apply(DbEntity.Shift shift, DbEntity.FacilityEscalationPolicy policy, DbEntity.FacilityEscalationStep step, DateTime now, bool recordOnly, HashSet<Guid> counted)
    {
        var offerTo = new List<DbEntity.Clinician>();
        var alert = new List<(Guid UserId, string Name, string Email)>();
        string summary;

        switch (step.Action)
        {
            case EscalationActionConstants.Favorites:
            {
                var eligible = await Eligible(shift);
                var reached = recordOnly ? counted : await Reached(shift.Id);
                var favorites = (await _context.FacilityFavorite.AsNoTracking().Where(x => x.FacilityId == shift.FacilityId).Select(x => x.ClinicianId).ToListAsync()).ToHashSet();
                offerTo = eligible.Where(x => favorites.Contains(x.Id) && !reached.Contains(x.Id)).ToList();
                summary = offerTo.Count == 0 ? "No favourite clinician is eligible" : $"Offered to {Plural(offerTo.Count, "favourite clinician")}";
                break;
            }
            case EscalationActionConstants.FloatPool:
            {
                var reached = recordOnly ? counted : await Reached(shift.Id);
                var today = FloatPoolRules.Today(now);
                var members = await _context.FloatPoolMember.AsNoTracking().Where(x => x.FacilityId == shift.FacilityId).ToListAsync();
                var pool = members.Where(x => FloatPoolRules.IsActive(x, today) && FloatPoolRules.CoversUnit(x, shift.FacilityUnitId)).Select(x => x.ClinicianId).ToHashSet();
                offerTo = (await Eligible(shift)).Where(x => pool.Contains(x.Id) && !reached.Contains(x.Id)).ToList();
                summary = pool.Count == 0 ? "The facility has no float pool members for this unit"
                    : offerTo.Count == 0 ? "No float pool member is eligible"
                    : $"Offered to {Plural(offerTo.Count, "float pool member")}";
                break;
            }
            case EscalationActionConstants.Agency:
            {
                var reached = recordOnly ? counted : await Reached(shift.Id);
                offerTo = (await Eligible(shift)).Where(x => !reached.Contains(x.Id)).ToList();
                summary = $"Offered to {Plural(offerTo.Count, "more eligible clinician")}";
                break;
            }
            case EscalationActionConstants.WidenRadius:
            {
                shift.RadiusBoostPercent += (int)step.Amount;
                var reached = recordOnly ? counted : await Reached(shift.Id);
                offerTo = (await Eligible(shift)).Where(x => !reached.Contains(x.Id)).ToList();
                summary = $"Travel radius widened by {(int)step.Amount}%; {Plural(offerTo.Count, "more clinician")} now within reach";
                break;
            }
            case EscalationActionConstants.AddIncentive:
            {
                var room = Math.Max(0m, policy.IncentiveCap - shift.IncentiveAmount);
                var add = Math.Min(step.Amount, room);
                if (add > 0)
                {
                    shift.IncentiveAmount += add;
                    shift.IncentiveNote ??= "Added because the shift is still open";
                    summary = $"Added {Money(add)}; the incentive is now {Money(shift.IncentiveAmount)}";
                }
                else
                {
                    summary = $"The incentive is already at the limit of {Money(policy.IncentiveCap)}";
                }

                if (add > 0)
                    offerTo = await Eligible(shift);
                break;
            }
            case EscalationActionConstants.AlertStaff:
            {
                var staff = await _context.AppUser.AsNoTracking()
                    .Where(x => x.IsActive && (x.Role == UserRoleConstants.Scheduler || x.Role == UserRoleConstants.AccountManager))
                    .Select(x => new { x.Id, x.DisplayName, x.Email })
                    .ToListAsync();
                alert = staff.Select(x => (x.Id, x.DisplayName, x.Email)).ToList();
                summary = $"Emailed {Plural(alert.Count, "person", "people")} on the agency team";
                break;
            }
            default:
                return true;
        }

        var audience = step.Action == EscalationActionConstants.AlertStaff ? alert.Count : offerTo.Count;
        _context.AddItem(new DbEntity.ShiftEscalationEvent
        {
            ShiftId = shift.Id, Action = step.Action, Position = step.Position, AppliedTimestamp = now, AudienceCount = audience, Summary = summary, IsHistory = recordOnly,
        });

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            _logger.LogInformation(exception, "Escalation step {Action} for shift {ShiftId} was applied by another run", step.Action, shift.Id);
            _context.ChangeTracker.Clear();
            return false;
        }

        if (recordOnly)
        {
            foreach (var clinician in offerTo)
                counted.Add(clinician.Id);
            return true;
        }

        await _audit.Record(new AuditEntry($"Escalate{step.Action}", "Shift", shift.Id, shift.FacilityId, summary));

        // Sequential on purpose: the daily throttle counts what earlier sends in this loop already logged.
        foreach (var clinician in offerTo)
            await _notifications.Send(NotificationTemplates.Offer(clinician, shift));

        foreach (var person in alert)
        {
            var subject = $"Still open: {NotificationTemplates.Discipline(shift.Discipline)} at {shift.Facility.Name}, {NotificationTemplates.WhenShort(shift)}";
            var body = $"{shift.Facility.Name}, {shift.FacilityUnit.Name}: {NotificationTemplates.When(shift)} has not been filled. " +
                       $"It has been offered to {Plural(await _context.ShiftEscalationEvent.AsNoTracking().Where(x => x.ShiftId == shift.Id).SumAsync(x => x.AudienceCount), "clinician")} so far. Open the board to take it from here.";
            await _notifications.Send(new NotificationRequest(NotificationKindConstants.EscalationAlert, null, person.UserId, shift.Id, person.Name, person.Email, subject, body));
        }

        return true;
    }

    /// <summary>The clinicians who can take the shift as it stands, favourites first, then nearest.</summary>
    private async Task<List<DbEntity.Clinician>> Eligible(DbEntity.Shift shift)
    {
        // The same shift at the same radius is asked about by several steps of one pass; the answer is kept for the pass only.
        if (_eligibleCache is { } cached && cached.ShiftId == shift.Id && cached.Boost == shift.RadiusBoostPercent)
            return cached.Clinicians;
        var candidates = await _context.Clinician.AsNoTracking().Where(x => x.IsActive && x.Discipline == shift.Discipline).ToListAsync();
        var results = await _eligibility.EvaluateMany(shift, candidates.Select(x => x.Id).ToList());
        var favorites = (await _context.FacilityFavorite.AsNoTracking().Where(x => x.FacilityId == shift.FacilityId).Select(x => x.ClinicianId).ToListAsync()).ToHashSet();
        var ordered = candidates
            .Where(x => results[x.Id].IsEligible)
            .OrderByDescending(x => favorites.Contains(x.Id))
            .ThenBy(x => results[x.Id].DistanceMiles ?? double.MaxValue)
            .ThenBy(x => x.LastName)
            .ToList();
        _eligibleCache = (shift.Id, shift.RadiusBoostPercent, ordered);
        return ordered;
    }

    private (Guid ShiftId, int Boost, List<DbEntity.Clinician> Clinicians)? _eligibleCache;

    /// <summary>Clinicians an offer for this shift actually reached (a message that was skipped or failed did not reach anyone).</summary>
    private async Task<HashSet<Guid>> Reached(Guid shiftId)
        => (await _context.NotificationLog.AsNoTracking()
            .Where(x => x.ShiftId == shiftId && x.Kind == NotificationKindConstants.ShiftOffered && x.ClinicianId != null
                && x.Status != NotificationStatusConstants.Skipped && x.Status != NotificationStatusConstants.Failed)
            .Select(x => x.ClinicianId!.Value)
            .Distinct()
            .ToListAsync()).ToHashSet();

    private static string Plural(int count, string noun, string? plural = null) => $"{count} {(count == 1 ? noun : plural ?? noun + "s")}";

    private static string Money(decimal amount) => amount % 1 == 0 ? $"${amount:0}" : $"${amount:0.00}";
}
