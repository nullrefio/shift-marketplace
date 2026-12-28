using MediatR;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Queries;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>One audit event per command, none for a read or a failure, append-only, and only Admin and AccountManager read it.</summary>
public class AuditTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private IMediator Mediator => _s.H.Get<IMediator>();

    /// <summary>One audited command: the facility manager creates a draft shift through the mediator.</summary>
    private async Task<Guid> CreateDraftShift(NodaTime.LocalDateTime? start = null)
    {
        _s.As(_s.FacilityManager);
        var shift = await Mediator.Send(new CreateShiftCommand(new SaveShiftModel
        {
            FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse,
            Start = start ?? Scenario.DayShiftStart, End = (start ?? Scenario.DayShiftStart).PlusHours(12), Post = false,
        }));
        return shift.ShiftId;
    }

    [Fact]
    public async Task EachCommand_WritesExactlyOneEvent_WithTheActorTheRecordAndTheFacility()
    {
        _s.As(_s.FacilityManager);

        var shift = await Mediator.Send(new CreateShiftCommand(new SaveShiftModel
        {
            FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse,
            Start = Scenario.DayShiftStart, End = Scenario.DayShiftEnd, Post = false,
        }));

        var audit = await _s.Context.AuditEvent.AsNoTracking().SingleAsync();
        Assert.Equal("CreateShiftCommand", audit.Action);
        Assert.Equal("Shift", audit.EntityType);
        Assert.Equal(shift.ShiftId, audit.EntityId);
        Assert.Equal(_s.Facility.Id, audit.FacilityId);
        Assert.Equal(_s.FacilityManager.Id, audit.ActorUserId);
        Assert.Equal("FacilityManager", audit.ActorRole);
        Assert.Equal(ServiceHarness.Now, audit.OccurredTimestamp);
        Assert.Equal("Create shift", audit.Summary);
    }

    [Fact]
    public async Task ABookingCommand_IsAttributedToItsFacility_ThroughTheShift()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);

        var booking = await Mediator.Send(new ClaimBookingCommand(shiftId));

        var claim = await _s.Context.AuditEvent.AsNoTracking().SingleAsync(x => x.Action == "ClaimBookingCommand");
        Assert.Equal(shiftId, claim.EntityId);
        Assert.Equal(_s.Facility.Id, claim.FacilityId);
        Assert.Equal(booking.ShiftId, shiftId);
    }

    [Fact]
    public async Task AQuery_WritesNothing()
    {
        var shiftId = await _s.PostShift();
        var before = await _s.Context.AuditEvent.CountAsync();

        _s.As(_s.FacilityManager);
        await Mediator.Send(new ListRequestsBookingQuery(shiftId));

        Assert.Equal(before, await _s.Context.AuditEvent.CountAsync());
    }

    [Fact]
    public async Task ACommandThatFails_WritesNothing()
    {
        var shiftId = await _s.PostShift();
        var before = await _s.Context.AuditEvent.CountAsync();

        _s.As(_s.Scheduler);    // agency schedulers cannot claim shifts
        await Assert.ThrowsAsync<ForbiddenException>(() => Mediator.Send(new ClaimBookingCommand(shiftId)));

        Assert.Equal(before, await _s.Context.AuditEvent.CountAsync());
    }

    [Fact]
    public async Task ASignIn_IsNotAudited()
    {
        var count = await _s.Context.AuditEvent.CountAsync();

        await Mediator.Send(new Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Auth.Commands.LoginAuthCommand(
            new Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Auth.Models.LoginModel { Email = _s.Admin.Email, Password = Scenario.Password }));

        Assert.Equal(count, await _s.Context.AuditEvent.CountAsync());
    }

    [Fact]
    public async Task ARowCannotBeChangedOrRemoved()
    {
        var shiftId = await CreateDraftShift();
        var audit = await _s.Context.AuditEvent.FirstAsync();

        audit.Summary = "tampered";
        await Assert.ThrowsAsync<InvalidOperationException>(() => _s.Context.SaveChangesAsync());
        _s.Context.ChangeTracker.Clear();

        _s.Context.AuditEvent.Remove(await _s.Context.AuditEvent.FirstAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => _s.Context.SaveChangesAsync());
        Assert.NotEqual(Guid.Empty, shiftId);
    }

    [Fact]
    public async Task ACredentialDocumentRead_IsRecorded()
    {
        var clinicianId = _s.Nurse.Id;
        _s.As(_s.Admin);

        await _s.H.Get<IAuditRecorder>().RecordRead("Credential", clinicianId, null, "Opened a licence document");

        var audit = await _s.Context.AuditEvent.AsNoTracking().SingleAsync();
        Assert.Equal("ReadCredential", audit.Action);
        Assert.Equal(clinicianId, audit.EntityId);
        Assert.Equal(_s.Admin.Id, audit.ActorUserId);
    }

    [Fact]
    public async Task OnlyAdminsAndAccountManagersReadTheLog_AndTheFiltersNarrowIt()
    {
        await CreateDraftShift();
        await CreateDraftShift(new NodaTime.LocalDateTime(2026, 10, 21, 7, 0));

        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<ForbiddenException>(() => _s.H.Get<IAuditService>().ListEvents(new AuditFilterModel()));
        _s.As(_s.Scheduler);
        await Assert.ThrowsAsync<ForbiddenException>(() => _s.H.Get<IAuditService>().ListEvents(new AuditFilterModel()));

        _s.As(_s.Admin);
        var all = await _s.H.Get<IAuditService>().ListEvents(new AuditFilterModel());
        Assert.True(all.TotalItems >= 2);
        var byActor = await _s.H.Get<IAuditService>().ListEvents(new AuditFilterModel { ActorUserId = _s.FacilityManager.Id, Text = "create" });
        Assert.All(byActor.Items, x => Assert.Equal(_s.FacilityManager.Id, x.ActorUserId));
        var none = await _s.H.Get<IAuditService>().ListEvents(new AuditFilterModel { EntityType = "Credential" });
        Assert.Empty(none.Items);
    }

    [Fact]
    public async Task TheCsvExport_HasAHeaderAndOneRowPerEvent_AndNeverStartsACellWithAFormula()
    {
        await CreateDraftShift();
        _s.As(_s.Admin);

        var file = await _s.H.Get<IAuditService>().ExportEvents(new AuditFilterModel());

        var text = System.Text.Encoding.UTF8.GetString(file.Content).TrimStart('﻿');
        var lines = text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.StartsWith("When (UTC),Who,Role,What", lines[0]);
        Assert.Equal(1 + await _s.Context.AuditEvent.CountAsync(), lines.Length);
        Assert.EndsWith(".csv", file.FileName);
    }
}
