using MediatR;
using Nullref.Common.ModelBases.Exceptions;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>The export shows the credential that was valid on the shift date, not today's, plus who approved.</summary>
public class ComplianceTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private IComplianceService Compliance => _s.H.Get<IComplianceService>();
    private static ComplianceExportFilterModel October => new() { From = new LocalDate(2026, 10, 1), To = new LocalDate(2026, 10, 31) };

    /// <summary>Books and works the scenario's day shift (Tuesday 20 October). Returns the shift's id.</summary>
    private async Task<Guid> WorkTheShift(bool viaRequest)
    {
        var shiftId = await _s.PostShift(claimMode: viaRequest ? ClaimModeConstants.Request : ClaimModeConstants.InstantBook);
        Guid bookingId;
        if (viaRequest)
        {
            _s.As(_s.NurseUser);
            await _s.H.Get<IMediator>().Send(new RequestBookingCommand(shiftId, new RequestShiftModel()));
            _s.As(_s.FacilityManager);
            var request = (await _s.H.Get<IBookingService>().ListRequests(shiftId)).Single();
            bookingId = (await _s.H.Get<IMediator>().Send(new AcceptBookingCommand(shiftId, request.RequestId))).BookingId;
        }
        else
        {
            _s.As(_s.NurseUser);
            bookingId = (await _s.H.Get<IBookingService>().Claim(shiftId)).BookingId;
        }

        var start = await _s.StartOf(shiftId);
        _s.As(_s.NurseUser);
        _s.H.Clock.Set(start.AddMinutes(2));
        await _s.H.Get<IBookingService>().CheckIn(bookingId, new SaveCheckPointModel());
        _s.H.Clock.Set(start.AddHours(12));
        await _s.H.Get<IBookingService>().CheckOut(bookingId, new SaveCheckPointModel());
        return shiftId;
    }

    [Fact]
    public async Task TheRow_ShowsTheLicenceThatWasValidOnTheShiftDate_EvenAfterItHasSinceExpired()
    {
        await WorkTheShift(viaRequest: false);

        // Months later the licence is revoked and the BLS has lapsed. The shift was worked before that.
        foreach (var credential in await _s.Context.ClinicianCredentialSnapshot.ToListAsync())
        {
            credential.Status = CredentialStatusConstants.Expired;
            credential.ExpiresOn = new DateOnly(2026, 10, 21);
        }
        await _s.Context.SaveChangesAsync();
        _s.H.Clock.Set(new DateTime(2027, 6, 1, 12, 0, 0, DateTimeKind.Utc));

        _s.As(_s.Admin);
        var row = Assert.Single(await Compliance.ListFacility(_s.Facility.Id, October));

        Assert.True(row.CredentialsRecorded);
        Assert.Equal(new LocalDate(2026, 10, 20), row.CredentialsValidOn);
        Assert.Contains(row.Credentials, x => x.StartsWith("Registered nurse license, TX, valid to 2027-12-31"));
        Assert.Contains(row.Credentials, x => x.StartsWith("BLS, valid to 2027-12-31"));
        Assert.Contains(row.Credentials, x => x.StartsWith("Exclusion check clear"));
    }

    [Fact]
    public async Task ApprovedBy_NamesTheFacilityUserWhoAcceptedTheRequest_OrSaysTheClinicianClaimedIt()
    {
        await WorkTheShift(viaRequest: true);
        _s.As(_s.Admin);
        var accepted = Assert.Single(await Compliance.ListFacility(_s.Facility.Id, October));
        Assert.Equal("manager (FacilityManager)", accepted.ApprovedBy);
        Assert.NotNull(accepted.CheckedIn);
        Assert.NotNull(accepted.CheckedOut);
        Assert.Equal(new LocalDateTime(2026, 10, 20, 7, 0), accepted.ScheduledStart);
    }

    [Fact]
    public async Task ADirectClaim_HasNoApprover()
    {
        await WorkTheShift(viaRequest: false);
        _s.As(_s.Admin);
        var row = Assert.Single(await Compliance.ListFacility(_s.Facility.Id, October));
        Assert.StartsWith("Claimed by the clinician", row.ApprovedBy);
    }

    [Fact]
    public async Task OnlyWorkedShifts_InTheRange_AreListed()
    {
        await WorkTheShift(viaRequest: false);
        await _s.PostShift(new LocalDateTime(2026, 10, 27, 7, 0), new LocalDateTime(2026, 10, 27, 19, 0));   // posted, never worked
        _s.As(_s.Admin);

        Assert.Single(await Compliance.ListFacility(_s.Facility.Id, October));
        Assert.Empty(await Compliance.ListFacility(_s.Facility.Id, new ComplianceExportFilterModel { From = new LocalDate(2026, 11, 1), To = new LocalDate(2026, 11, 30) }));
    }

    [Fact]
    public async Task ABookingFromBeforeTheCheckWasStored_SaysSo_InsteadOfInventingCredentials()
    {
        await WorkTheShift(viaRequest: false);
        var booking = await _s.Context.Booking.FirstAsync();
        booking.EligibilitySnapshotJson = null;
        await _s.Context.SaveChangesAsync();
        _s.As(_s.Admin);

        var row = Assert.Single(await Compliance.ListFacility(_s.Facility.Id, October));
        var csv = System.Text.Encoding.UTF8.GetString((await Compliance.ExportFacility(_s.Facility.Id, October)).Content);

        Assert.False(row.CredentialsRecorded);
        Assert.Empty(row.Credentials);
        Assert.Contains("Not recorded when this shift was booked", csv);
    }

    [Fact]
    public async Task AFacilityManagerExportsTheirOwnFacility_AndNobodyElsesIsFound()
    {
        await WorkTheShift(viaRequest: false);
        var other = new Facility { Name = "Other Hospital", TimeZoneId = "America/Chicago", State = "TX" };
        _s.Context.Facility.Add(other);
        await _s.Context.SaveChangesAsync();

        _s.As(_s.FacilityManager);
        Assert.Single(await Compliance.ListFacility(_s.Facility.Id, October));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Compliance.ListFacility(other.Id, October));
    }

    [Fact]
    public async Task ASchedulerAndAClinician_AreForbidden()
    {
        _s.As(_s.Scheduler);
        await Assert.ThrowsAsync<ForbiddenException>(() => Compliance.ListFacility(_s.Facility.Id, October));
        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => Compliance.ListFacility(_s.Facility.Id, October));
    }

    [Fact]
    public async Task TheCsv_QuotesCommasAndNeutralisesFormulas()
    {
        Assert.Equal("\"a,b\"", CsvWriter.Escape("a,b"));
        Assert.Equal("'=SUM(A1)", CsvWriter.Escape("=SUM(A1)"));
        Assert.Equal("'@x", CsvWriter.Escape("@x"));
        Assert.Equal("-5", CsvWriter.Escape("-5"));         // a plain number stays a number
        Assert.Equal("say \"\"hi\"\"".Insert(0, "\"").Insert(11, "\""), CsvWriter.Escape("say \"hi\""));
        await Task.CompletedTask;
    }

    [Fact]
    public void TheDateRange_IsValidated()
    {
        Assert.Throws<RequestValidationException>(() => new ComplianceExportFilterModel { From = new LocalDate(2026, 10, 5), To = new LocalDate(2026, 10, 1) }.Validate());
        Assert.Throws<RequestValidationException>(() => new ComplianceExportFilterModel { From = new LocalDate(2025, 1, 1), To = new LocalDate(2026, 10, 1) }.Validate());
        new ComplianceExportFilterModel { From = new LocalDate(2026, 1, 1), To = new LocalDate(2026, 12, 31) }.Validate();
    }
}
