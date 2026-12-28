using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Services;

public interface IEscalationService
{
    [QueryMethod]
    Task<EscalationPolicyModel> Get(Guid facilityId);
    [CommandMethod]
    Task<EscalationPolicyModel> Save(Guid facilityId, SaveEscalationPolicyModel model);
    [QueryMethod]
    Task<ShiftEscalationModel> Timeline(Guid shiftId);
}

/// <summary>
/// A facility's escalation plan and a shift's escalation timeline. A facility manager edits only their own
/// facility's plan; the agency admin edits any. The plan is applied by <see cref="IEscalationEngine"/>.
/// </summary>
[ScopedLifetime]
public class EscalationService : ServiceBase, IEscalationService
{
    public EscalationService(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task<EscalationPolicyModel> Get(Guid facilityId)
    {
        await RequirePermission(PermissionConstants.EscalationManage);
        await GetVisibleFacility(facilityId);
        return await Load(facilityId);
    }

    public async Task<EscalationPolicyModel> Save(Guid facilityId, SaveEscalationPolicyModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.EscalationManage);
        await GetVisibleFacility(facilityId);

        var policy = await _context.FacilityEscalationPolicy.FirstOrDefaultAsync(x => x.FacilityId == facilityId);
        if (policy is null)
        {
            policy = new DbEntity.FacilityEscalationPolicy { FacilityId = facilityId };
            _context.AddItem(policy);
        }

        policy.IsEnabled = model.IsEnabled;
        policy.IncentiveCap = model.IncentiveCap;

        // Edit in place by action, so a step keeps its row (and a shift's applied-step record keeps meaning) when only its timing changes.
        var existing = await _context.FacilityEscalationStep.Where(x => x.FacilityId == facilityId).ToListAsync();
        foreach (var gone in existing.Where(x => model.Steps.All(s => s.Action != x.Action)))
            _context.DeleteItem(gone);

        for (var i = 0; i < model.Steps.Count; i++)
        {
            var incoming = model.Steps[i];
            var row = existing.FirstOrDefault(x => x.Action == incoming.Action);
            if (row is null)
            {
                row = new DbEntity.FacilityEscalationStep { FacilityId = facilityId, Action = incoming.Action };
                _context.AddItem(row);
            }

            row.Position = i + 1;
            row.MinutesAfterPost = incoming.MinutesAfterPost;
            row.MinutesBeforeStart = incoming.MinutesBeforeStart;
            row.Amount = incoming.Action is EscalationActionConstants.WidenRadius or EscalationActionConstants.AddIncentive ? incoming.Amount : 0m;
        }

        await _context.SaveChangesAsync();
        return await Load(facilityId);
    }

    public async Task<ShiftEscalationModel> Timeline(Guid shiftId)
    {
        await RequirePermission(PermissionConstants.ShiftView);
        var visible = await GetVisibleShift(shiftId);
        var shift = await _context.Shift.AsNoTracking().FirstAsync(x => x.Id == visible.Id);

        var policy = await _context.FacilityEscalationPolicy.AsNoTracking().FirstOrDefaultAsync(x => x.FacilityId == shift.FacilityId);
        var events = await _context.ShiftEscalationEvent.AsNoTracking().Where(x => x.ShiftId == shiftId).OrderBy(x => x.AppliedTimestamp).ThenBy(x => x.Position).ToListAsync();
        var model = new ShiftEscalationModel { ShiftId = shiftId, IsEnabled = policy?.IsEnabled == true };

        if (shift.PostedTimestamp is { } posted)
            model.Items.Add(new EscalationTimelineItemModel { Kind = "posted", Label = "Posted", At = Utc(posted), Done = true });

        foreach (var applied in events)
            model.Items.Add(new EscalationTimelineItemModel
            {
                Kind = "step", Action = applied.Action, Label = EscalationText.Label(applied.Action), Detail = applied.Summary,
                At = Utc(applied.AppliedTimestamp), Done = true, AudienceCount = applied.AudienceCount,
            });

        // What is still to come, only while the shift is open and the plan is on.
        if (policy?.IsEnabled == true && shift.Status == ShiftStatusConstants.Open && shift.PostedTimestamp is { } postedAt)
        {
            var steps = await _context.FacilityEscalationStep.AsNoTracking().Where(x => x.FacilityId == shift.FacilityId).OrderBy(x => x.Position).ToListAsync();
            foreach (var step in steps.Where(x => events.All(e => e.Action != x.Action)))
                model.Items.Add(new EscalationTimelineItemModel
                {
                    Kind = "step", Action = step.Action, Label = EscalationText.Label(step.Action), Done = false,
                    At = EscalationSchedule.DueAt(postedAt, shift.StartTimestamp, step.MinutesAfterPost, step.MinutesBeforeStart) is { } due ? Utc(due) : null,
                });
        }

        if (shift.FilledTimestamp is { } filled)
        {
            var last = events.LastOrDefault(x => x.AppliedTimestamp <= filled);
            model.Items.Add(new EscalationTimelineItemModel
            {
                Kind = "filled", Label = "Filled", At = Utc(filled), Done = true,
                Detail = last is null ? "Before any escalation step" : $"After: {EscalationText.Label(last.Action).ToLowerInvariant()}",
            });
        }

        model.Items = model.Items
            .OrderBy(x => x.Kind == "posted" ? 0 : x.Kind == "filled" ? 3 : x.Done ? 1 : 2)
            .ThenBy(x => x.At ?? DateTime.MaxValue)
            .ToList();
        return model;
    }

    private async Task<EscalationPolicyModel> Load(Guid facilityId)
    {
        var policy = await _context.FacilityEscalationPolicy.AsNoTracking().FirstOrDefaultAsync(x => x.FacilityId == facilityId);
        var steps = policy is null
            ? EscalationSchedule.SuggestedSteps(facilityId)
            : await _context.FacilityEscalationStep.AsNoTracking().Where(x => x.FacilityId == facilityId).OrderBy(x => x.Position).ToListAsync();
        return new EscalationPolicyModel
        {
            FacilityId = facilityId,
            IsEnabled = policy?.IsEnabled ?? false,
            IncentiveCap = policy?.IncentiveCap ?? EscalationSchedule.SuggestedIncentiveCap,
            Steps = steps.Select(x => x.ToModel()).ToList(),
        };
    }

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
