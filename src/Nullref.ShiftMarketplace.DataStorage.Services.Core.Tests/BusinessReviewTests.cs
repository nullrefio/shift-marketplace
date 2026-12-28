using Nullref.Common.ModelBases.Exceptions;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;
using Nullref.ShiftMarketplace.Integrations.Documents;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>The monthly review, its PDF, its email, and the job that sends it once on the first of the month.</summary>
public class BusinessReviewTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private IBusinessReviewService Reviews => _s.H.Get<IBusinessReviewService>();

    private async Task AddShift(ShiftStatusConstants status, DateTime startUtc, bool unfilled = false)
    {
        var shift = new Shift
        {
            FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse, StartTimestamp = startUtc, EndTimestamp = startUtc.AddHours(12),
            TimeZoneId = _s.Facility.TimeZoneId, ShiftType = ShiftTypeConstants.Day, UnpaidBreakMinutes = 30, BillRate = 100m, PayRate = 60m, Status = status,
            PostedTimestamp = startUtc.AddDays(-3), FilledTimestamp = unfilled ? null : startUtc.AddDays(-2), RequiredCertifications = [CertificationConstants.Bls],
        };
        _s.Context.Shift.Add(shift);
        if (!unfilled)
            _s.Context.Booking.Add(new Booking
            {
                ShiftId = shift.Id, ClinicianId = _s.Nurse.Id, Status = BookingStatusConstants.Completed, BookedTimestamp = startUtc.AddDays(-2),
                CheckInTimestamp = startUtc, CheckOutTimestamp = startUtc.AddHours(12),
            });
        await _s.Context.SaveChangesAsync();
    }

    [Fact]
    public async Task TheReview_CountsTheMonthsShifts_AndNamesTheClinicianWhoWorkedThem()
    {
        await AddShift(ShiftStatusConstants.Completed, new DateTime(2026, 9, 8, 13, 0, 0, DateTimeKind.Utc));
        await AddShift(ShiftStatusConstants.Completed, new DateTime(2026, 9, 15, 13, 0, 0, DateTimeKind.Utc));
        await AddShift(ShiftStatusConstants.Unfilled, new DateTime(2026, 9, 22, 13, 0, 0, DateTimeKind.Utc), unfilled: true);
        await AddShift(ShiftStatusConstants.Completed, new DateTime(2026, 8, 25, 13, 0, 0, DateTimeKind.Utc));    // a different month
        _s.As(_s.FacilityManager);

        var review = await Reviews.GetReview(_s.Facility.Id, "2026-09");

        Assert.Equal("September 2026", review.MonthLabel);
        Assert.False(review.IsMonthInProgress);
        Assert.Equal(new LocalDate(2026, 9, 30), review.CoversThrough);
        Assert.Equal(3, review.Fill.Posted);
        Assert.Equal(2, review.Spend.ShiftsWorked);
        Assert.Equal(2300m, review.Spend.Revenue);
        Assert.Null(review.Spend.PayCost);                      // a facility never sees pay cost
        Assert.Null(review.Spend.GrossMargin);
        var top = Assert.Single(review.TopClinicians);
        Assert.Equal("Casey Nurse", top.Name);
        Assert.Equal(2, top.Shifts);
        Assert.Equal(23m, top.Hours);
        Assert.Single(review.UnmetHighlights);
        Assert.Contains("went unfilled", review.UnmetHighlights[0]);
    }

    [Fact]
    public async Task TheCurrentMonth_IsMarkedInProgress_AndFutureShiftsAreLeftOutOfTheFigures()
    {
        await AddShift(ShiftStatusConstants.Completed, new DateTime(2026, 10, 7, 13, 0, 0, DateTimeKind.Utc));
        await AddShift(ShiftStatusConstants.Open, new DateTime(2026, 10, 28, 13, 0, 0, DateTimeKind.Utc), unfilled: true);   // after the pinned 14 October
        _s.As(_s.FacilityManager);

        var review = await Reviews.GetReview(_s.Facility.Id, "2026-10");

        Assert.True(review.IsMonthInProgress);
        Assert.Equal(new LocalDate(2026, 10, 14), review.CoversThrough);
        Assert.Equal(1, review.Fill.Posted);
        Assert.Empty(review.UnmetHighlights);
    }

    [Fact]
    public async Task ABadOrFutureMonth_IsRejected()
    {
        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<RequestValidationException>(() => Reviews.GetReview(_s.Facility.Id, "September"));
        await Assert.ThrowsAsync<RequestValidationException>(() => Reviews.GetReview(_s.Facility.Id, "2026-13"));
        await Assert.ThrowsAsync<RequestValidationException>(() => Reviews.GetReview(_s.Facility.Id, "2026-11"));
    }

    [Fact]
    public async Task WhoMaySee_FollowsThePlan()
    {
        foreach (var user in new[] { _s.Admin, _s.FacilityManager })
        {
            _s.As(user);
            await Reviews.GetReview(_s.Facility.Id, "2026-09");
        }

        _s.As(_s.Scheduler);
        await Assert.ThrowsAsync<ForbiddenException>(() => Reviews.GetReview(_s.Facility.Id, "2026-09"));
        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => Reviews.GetReview(_s.Facility.Id, "2026-09"));
    }

    [Fact]
    public async Task ThePdf_IsAValidPdf_WithTheFiguresInIt()
    {
        await AddShift(ShiftStatusConstants.Completed, new DateTime(2026, 9, 8, 13, 0, 0, DateTimeKind.Utc));
        _s.As(_s.FacilityManager);

        var file = await Reviews.GetPdf(_s.Facility.Id, "2026-09");
        var text = System.Text.Encoding.Latin1.GetString(file.Content);

        Assert.StartsWith("%PDF-1.4", text);
        Assert.EndsWith("%%EOF\n", text);
        Assert.Contains("General Hospital: business review", text);
        Assert.Contains("$1,150", text);
        Assert.Equal("business-review-general-hospital-2026-09.pdf", file.FileName);
    }

    [Fact]
    public async Task ThePdfRenderer_BreaksLongContentOverPages_AndSurvivesAwkwardCharacters()
    {
        var lines = Enumerable.Range(0, 200).Select(i => $"Line {i} with (brackets), a backslash \\ and a snowman ☃ that Latin-1 cannot show").ToList();
        var bytes = await new Integrations.Documents.Services.SimulatedPdfRenderer().Render(new PdfDocument("T", "S", [new PdfSection("H", lines)]));
        var text = System.Text.Encoding.Latin1.GetString(bytes);

        Assert.Matches(@"/Count [3-9]", text);
        Assert.Contains("snowman ?", text);
        Assert.Contains("\\(brackets\\)", text);
    }

    [Fact]
    public async Task Emailing_GoesToTheFacilitysManagers_AndIsLogged()
    {
        _s.As(_s.FacilityManager);

        var result = await Reviews.EmailReview(_s.Facility.Id, "2026-09");

        Assert.Equal(1, result.Recipients);
        Assert.Equal("September 2026", result.MonthLabel);
        // One row per channel, all for the one manager.
        var logs = await _s.Context.NotificationLog.AsNoTracking().Where(x => x.Kind == NotificationKindConstants.BusinessReviewReady).ToListAsync();
        Assert.NotEmpty(logs);
        Assert.All(logs, x => Assert.Equal(_s.FacilityManager.Id, x.RecipientUserId));
        Assert.Equal(1, await _s.Context.AuditEvent.CountAsync(x => x.Action == "BusinessReviewEmailed" && x.Summary == "2026-09"));
    }

    [Fact]
    public async Task TheJob_SendsLastMonthsReviewOnTheFirstAfterSevenLocal_AndOnlyOnce()
    {
        var job = _s.H.Create<BusinessReviewJob>();

        // 1 November 2026 06:00 Chicago (CST, UTC-6) is 12:00 UTC: too early locally? 06:00 < 07:00.
        _s.H.Clock.Set(new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));
        await job.Process();
        Assert.Equal(0, await _s.Context.NotificationLog.CountAsync(x => x.Kind == NotificationKindConstants.BusinessReviewReady));

        _s.H.Clock.Set(new DateTime(2026, 11, 1, 13, 0, 0, DateTimeKind.Utc));    // 07:00 local
        await job.Process();
        _s.H.Clock.Set(new DateTime(2026, 11, 1, 14, 0, 0, DateTimeKind.Utc));
        await job.Process();
        var sent = await _s.Context.NotificationLog.CountAsync(x => x.Kind == NotificationKindConstants.BusinessReviewReady);
        Assert.True(sent > 0);
        Assert.Equal(1, await _s.Context.AuditEvent.CountAsync(x => x.Action == "BusinessReviewEmailed" && x.Summary == "2026-10"));

        _s.H.Clock.Set(new DateTime(2026, 11, 2, 14, 0, 0, DateTimeKind.Utc));    // not the first
        await job.Process();
        Assert.Equal(sent, await _s.Context.NotificationLog.CountAsync(x => x.Kind == NotificationKindConstants.BusinessReviewReady));
    }

    [Fact]
    public void TheMonthParser_AcceptsOnlyYyyyMm()
    {
        Assert.True(BusinessReviewMonth.TryParse("2026-09", out var d));
        Assert.Equal(new LocalDate(2026, 9, 1), d);
        Assert.False(BusinessReviewMonth.TryParse("2026-9", out _));
        Assert.False(BusinessReviewMonth.TryParse("2026-09-01", out _));
        Assert.False(BusinessReviewMonth.TryParse(null, out _));
    }
}
