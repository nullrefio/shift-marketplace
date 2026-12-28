using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>The escalation waterfall. The scenario shift starts 2026-10-20 at 12:00 UTC.</summary>
public class EscalationTests : IDisposable
{
    private static readonly DateTime Posted = new(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc);
    private readonly Scenario _s = new();
    private readonly Clinician _other;

    public EscalationTests()
    {
        _s.H.Clock.Set(Posted);
        (_other, _) = _s.AddNurse("Olive", "Other");
        _s.Context.FacilityFavorite.Add(new FacilityFavorite { FacilityId = _s.Facility.Id, ClinicianId = _s.Nurse.Id });
        _s.Context.SaveChanges();
    }

    public void Dispose() => _s.Dispose();

    private IEscalationService Escalation => _s.H.Get<IEscalationService>();

    private static SaveEscalationPolicyModel Plan(bool enabled = true, decimal cap = 150m, params SaveEscalationStepModel[] steps)
        => new() { IsEnabled = enabled, IncentiveCap = cap, Steps = steps.Length == 0 ? Suggested() : [.. steps] };

    private static List<SaveEscalationStepModel> Suggested() => EscalationSchedule.SuggestedSteps(Guid.Empty)
        .Select(x => new SaveEscalationStepModel { Action = x.Action, MinutesAfterPost = x.MinutesAfterPost, MinutesBeforeStart = x.MinutesBeforeStart, Amount = x.Amount })
        .ToList();

    private static SaveEscalationStepModel Step(EscalationActionConstants action, int? afterPost, int? beforeStart, decimal amount = 0)
        => new() { Action = action, MinutesAfterPost = afterPost, MinutesBeforeStart = beforeStart, Amount = amount };

    private async Task EnablePlan(SaveEscalationPolicyModel? plan = null)
    {
        _s.As(_s.FacilityManager);
        await Escalation.Save(_s.Facility.Id, plan ?? Plan());
    }

    private async Task<HashSet<Guid>> Offered(Guid shiftId)
        => (await _s.Context.NotificationLog.AsNoTracking()
            .Where(x => x.ShiftId == shiftId && x.Kind == NotificationKindConstants.ShiftOffered && x.Channel == NotificationChannelConstants.Log && x.Status == NotificationStatusConstants.Sent)
            .Select(x => x.ClinicianId!.Value).ToListAsync()).ToHashSet();

    private async Task Run(DateTime at)
    {
        _s.H.Clock.Set(at);
        await _s.H.Create<EscalationJob>().Process();
    }

    private async Task<List<EscalationActionConstants>> Applied(Guid shiftId)
        => await _s.Context.ShiftEscalationEvent.AsNoTracking().Where(x => x.ShiftId == shiftId).OrderBy(x => x.Position).Select(x => x.Action).ToListAsync();

    [Fact]
    public async Task APlanThatWasNeverSaved_IsShownSwitchedOff_AndPostingOffersEveryoneAtOnce()
    {
        _s.As(_s.FacilityManager);
        var plan = await Escalation.Get(_s.Facility.Id);
        Assert.False(plan.IsEnabled);
        Assert.Equal(6, plan.Steps.Count);
        Assert.Equal(150m, plan.IncentiveCap);

        var shiftId = await _s.PostShift();

        Assert.Equal(2, (await Offered(shiftId)).Count);
        Assert.Empty(await Applied(shiftId));
    }

    [Fact]
    public async Task PostingWithAPlan_OffersTheFavouritesFirst_AndLeavesTheRestForLater()
    {
        await EnablePlan();

        var shiftId = await _s.PostShift();

        Assert.Equal([_s.Nurse.Id], await Offered(shiftId));
        Assert.Equal([EscalationActionConstants.Favorites], await Applied(shiftId));
    }

    [Fact]
    public async Task TheAgencyStep_ReachesEveryoneElse_AfterTwoHours_AndNobodyIsOfferedTwice()
    {
        await EnablePlan();
        var shiftId = await _s.PostShift();

        await Run(Posted.AddMinutes(45));
        Assert.Equal([EscalationActionConstants.Favorites, EscalationActionConstants.FloatPool], await Applied(shiftId));
        Assert.Single(await Offered(shiftId));

        await Run(Posted.AddMinutes(125));
        Assert.Equal([_s.Nurse.Id, _other.Id], (await Offered(shiftId)).OrderBy(x => x == _s.Nurse.Id ? 0 : 1));
        Assert.Equal(1, await _s.Context.NotificationLog.CountAsync(x => x.ShiftId == shiftId && x.ClinicianId == _s.Nurse.Id && x.Channel == NotificationChannelConstants.Log && x.Kind == NotificationKindConstants.ShiftOffered));
    }

    [Fact]
    public async Task RunningTheJobTwice_AppliesEachStepOnce()
    {
        await EnablePlan();
        var shiftId = await _s.PostShift();

        await Run(Posted.AddHours(3));
        var sent = await _s.Context.NotificationLog.CountAsync(x => x.ShiftId == shiftId);
        var events = await _s.Context.ShiftEscalationEvent.CountAsync(x => x.ShiftId == shiftId);
        await Run(Posted.AddHours(3));
        await Run(Posted.AddHours(3).AddMinutes(5));

        Assert.Equal(events, await _s.Context.ShiftEscalationEvent.CountAsync(x => x.ShiftId == shiftId));
        Assert.Equal(sent, await _s.Context.NotificationLog.CountAsync(x => x.ShiftId == shiftId));
    }

    [Fact]
    public async Task TheIncentive_IsAVisibleLine_AndNeverPassesTheCap()
    {
        await EnablePlan(Plan(true, 60m,
            Step(EscalationActionConstants.Favorites, 0, null),
            Step(EscalationActionConstants.AddIncentive, null, 12 * 60, 50)));
        var shiftId = await _s.PostShift();
        var shift = await _s.Context.Shift.FirstAsync(x => x.Id == shiftId);
        shift.IncentiveAmount = 30m;
        shift.IncentiveNote = "Weekend premium";
        await _s.Context.SaveChangesAsync();

        await Run(new DateTime(2026, 10, 19, 23, 0, 0, DateTimeKind.Utc)); // 13 h before the start: not yet
        Assert.Equal(30m, (await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).IncentiveAmount);

        await Run(new DateTime(2026, 10, 20, 1, 0, 0, DateTimeKind.Utc)); // 11 h before
        var after = await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId);
        Assert.Equal(60m, after.IncentiveAmount);
        Assert.Equal("Weekend premium", after.IncentiveNote);
        var incentive = await _s.Context.ShiftEscalationEvent.AsNoTracking().SingleAsync(x => x.ShiftId == shiftId && x.Action == EscalationActionConstants.AddIncentive);
        Assert.Contains("$30", incentive.Summary);
        Assert.Contains("$60", incentive.Summary);
    }

    [Fact]
    public async Task AnIncentiveAlreadyAtTheCap_IsRecorded_ButAddsNothing()
    {
        await EnablePlan(Plan(true, 50m, Step(EscalationActionConstants.AddIncentive, 0, null, 50)));
        var shiftId = await _s.PostShift();
        await Run(Posted.AddMinutes(10));
        Assert.Equal(50m, (await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).IncentiveAmount);

        _s.Context.ShiftEscalationEvent.RemoveRange(_s.Context.ShiftEscalationEvent.Where(x => x.ShiftId == shiftId));
        await _s.Context.SaveChangesAsync();
        await Run(Posted.AddMinutes(20));

        Assert.Equal(50m, (await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).IncentiveAmount);
        Assert.Contains("limit", (await _s.Context.ShiftEscalationEvent.AsNoTracking().SingleAsync(x => x.ShiftId == shiftId)).Summary);
    }

    [Fact]
    public async Task WideningTheRadius_BringsInAClinicianWhoWasTooFarAway()
    {
        var (far, _) = _s.AddNurse("Faye", "Far");
        far.HomeLatitude = 33.7; // about 64 miles north; her radius is 50
        far.TravelRadiusMiles = 50;
        await _s.Context.SaveChangesAsync();
        await EnablePlan(Plan(true, 150m,
            Step(EscalationActionConstants.Agency, 0, null),
            Step(EscalationActionConstants.WidenRadius, null, 24 * 60, 50)));

        var shiftId = await _s.PostShift();
        Assert.DoesNotContain(far.Id, await Offered(shiftId));

        await Run(new DateTime(2026, 10, 19, 11, 0, 0, DateTimeKind.Utc)); // 25 h before: not yet
        Assert.DoesNotContain(far.Id, await Offered(shiftId));

        await Run(new DateTime(2026, 10, 19, 13, 0, 0, DateTimeKind.Utc)); // 23 h before
        Assert.Contains(far.Id, await Offered(shiftId));
        Assert.Equal(50, (await _s.Context.Shift.AsNoTracking().FirstAsync(x => x.Id == shiftId)).RadiusBoostPercent);
    }

    [Fact]
    public async Task AShiftFilledBetweenRuns_StopsEscalating()
    {
        await EnablePlan();
        var shiftId = await _s.PostShift();
        var shift = await _s.Context.Shift.FirstAsync(x => x.Id == shiftId);
        shift.Status = ShiftStatusConstants.Filled;
        shift.FilledTimestamp = Posted.AddMinutes(10);
        await _s.Context.SaveChangesAsync();

        await Run(Posted.AddHours(5));

        Assert.Equal([EscalationActionConstants.Favorites], await Applied(shiftId));
    }

    [Fact]
    public async Task TheAlertStep_EmailsTheAgencyTeam()
    {
        await EnablePlan(Plan(true, 150m, Step(EscalationActionConstants.AlertStaff, null, 6 * 60)));
        var shiftId = await _s.PostShift();

        await Run(new DateTime(2026, 10, 20, 5, 0, 0, DateTimeKind.Utc)); // 7 h before: not yet
        Assert.Empty(await Applied(shiftId));

        await Run(new DateTime(2026, 10, 20, 7, 0, 0, DateTimeKind.Utc)); // 5 h before
        var alerts = await _s.Context.NotificationLog.AsNoTracking().Where(x => x.Kind == NotificationKindConstants.EscalationAlert && x.Channel == NotificationChannelConstants.Email).ToListAsync();
        Assert.Contains(_s.Scheduler.Id, alerts.Select(x => x.RecipientUserId!.Value));
        Assert.DoesNotContain(_s.FacilityManager.Id, alerts.Select(x => x.RecipientUserId!.Value));
    }

    [Fact]
    public async Task TheTimeline_ShowsWhatRan_WhatIsPlanned_AndWhereItWasFilled()
    {
        await EnablePlan();
        var shiftId = await _s.PostShift();
        await Run(Posted.AddMinutes(45));

        var timeline = await Escalation.Timeline(shiftId);
        Assert.True(timeline.IsEnabled);
        Assert.Equal("posted", timeline.Items[0].Kind);
        Assert.Equal([EscalationActionConstants.Favorites, EscalationActionConstants.FloatPool], timeline.Items.Where(x => x.Done && x.Kind == "step").Select(x => x.Action!.Value));
        var planned = timeline.Items.Where(x => !x.Done).ToList();
        Assert.Equal(4, planned.Count);
        Assert.All(planned, x => Assert.NotNull(x.At));

        var shift = await _s.Context.Shift.FirstAsync(x => x.Id == shiftId);
        shift.Status = ShiftStatusConstants.Filled;
        shift.FilledTimestamp = Posted.AddMinutes(50);
        await _s.Context.SaveChangesAsync();
        var filled = (await Escalation.Timeline(shiftId)).Items;
        Assert.Equal("filled", filled[^1].Kind);
        Assert.Contains("float pool", filled[^1].Detail);
        Assert.All(filled, x => Assert.True(x.Done));
    }

    [Fact]
    public async Task OnlyAFacilityManagerOfThatFacility_OrAnAdmin_CanChangeThePlan()
    {
        _s.As(_s.FacilityManager);
        await Escalation.Save(_s.Facility.Id, Plan());
        _s.As(_s.Admin);
        await Escalation.Save(_s.Facility.Id, Plan(false));

        _s.As(_s.Scheduler);
        await Assert.ThrowsAsync<ForbiddenException>(() => Escalation.Get(_s.Facility.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => Escalation.Save(_s.Facility.Id, Plan()));
        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => Escalation.Get(_s.Facility.Id));

        var elsewhere = new Facility { Name = "Elsewhere", TimeZoneId = "America/Chicago", State = "TX" };
        _s.Context.Facility.Add(elsewhere);
        await _s.Context.SaveChangesAsync();
        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Escalation.Get(elsewhere.Id));
    }

    [Fact]
    public async Task SavingAPlan_IsChecked_AndEditsKeepTheirRows()
    {
        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<RequestValidationException>(() => Escalation.Save(_s.Facility.Id, Plan(true, 100m, Step(EscalationActionConstants.Favorites, 0, null), Step(EscalationActionConstants.Favorites, 5, null))));
        await Assert.ThrowsAsync<RequestValidationException>(() => Escalation.Save(_s.Facility.Id, Plan(true, 100m, Step(EscalationActionConstants.Agency, null, null))));
        await Assert.ThrowsAsync<RequestValidationException>(() => Escalation.Save(_s.Facility.Id, Plan(true, 100m, Step(EscalationActionConstants.AddIncentive, 10, null, 0))));
        await Assert.ThrowsAsync<RequestValidationException>(() => Escalation.Save(_s.Facility.Id, new SaveEscalationPolicyModel { IsEnabled = true, IncentiveCap = 10m, Steps = [] }));

        await Escalation.Save(_s.Facility.Id, Plan());
        var ids = await _s.Context.FacilityEscalationStep.AsNoTracking().OrderBy(x => x.Position).Select(x => x.Id).ToListAsync();
        var reordered = Suggested();
        reordered.RemoveAt(1); // the float pool step goes
        reordered.Reverse();
        var saved = await Escalation.Save(_s.Facility.Id, new SaveEscalationPolicyModel { IsEnabled = true, IncentiveCap = 90m, Steps = reordered });

        Assert.Equal(5, saved.Steps.Count);
        Assert.Equal(EscalationActionConstants.AlertStaff, saved.Steps[0].Action);
        Assert.Equal(90m, saved.IncentiveCap);
        var after = await _s.Context.FacilityEscalationStep.AsNoTracking().Select(x => x.Id).ToListAsync();
        Assert.Equal(5, after.Intersect(ids).Count());
    }

    [Fact]
    public async Task TheAnalytics_CountFilledShifts_ByTheStepTheyWereFilledAfter()
    {
        await EnablePlan();
        var first = await _s.PostShift();
        await Run(Posted.AddMinutes(45));
        var second = await _s.PostShift(); // posted 45 minutes later: only its first step has run
        foreach (var (id, at) in new[] { (first, Posted.AddMinutes(50)), (second, Posted.AddMinutes(60)) })
        {
            var shift = await _s.Context.Shift.FirstAsync(x => x.Id == id);
            shift.Status = ShiftStatusConstants.Filled;
            shift.FilledTimestamp = at;
        }

        await _s.Context.SaveChangesAsync();
        _s.As(_s.Admin);

        var report = await _s.H.Get<Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Services.IAnalyticsService>()
            .GetEscalationFill(new Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models.AnalyticsFilterModel { From = new NodaTime.LocalDate(2026, 10, 1), To = new NodaTime.LocalDate(2026, 10, 31) });

        Assert.Equal(2, report.FilledTotal);
        Assert.Equal(["Favorites", "FloatPool"], report.Rows.Select(x => x.Key));
        Assert.All(report.Rows, x => Assert.Equal(50m, x.Percent));
    }

    [Fact]
    public async Task RecordingOnly_WritesHistory_WithRealAudiences_AndSendsNothing()
    {
        var shiftId = await _s.PostShift(); // no plan yet: both nurses were offered it
        await EnablePlan();
        var offers = await _s.Context.NotificationLog.CountAsync(x => x.ShiftId == shiftId);
        _s.H.Clock.Set(Posted.AddHours(3));

        var applied = await _s.H.Get<IEscalationEngine>().Advance(shiftId, recordOnly: true);

        Assert.Equal(3, applied); // favourites, float pool and agency are due; the rest are not
        var events = await _s.Context.ShiftEscalationEvent.AsNoTracking().Where(x => x.ShiftId == shiftId).OrderBy(x => x.Position).ToListAsync();
        Assert.All(events, x => Assert.True(x.IsHistory));
        Assert.Equal([1, 0, 1], events.Select(x => x.AudienceCount)); // the favourite, nobody (no pool yet), the one other nurse
        Assert.Equal(offers, await _s.Context.NotificationLog.CountAsync(x => x.ShiftId == shiftId));
    }
}
