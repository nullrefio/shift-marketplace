using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Utilities;
using Nullref.ShiftMarketplace.Integrations.Documents;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Services;

public interface IBusinessReviewService
{
    /// <summary>The review for one facility and month ("2026-09").</summary>
    [QueryMethod("Get")]
    Task<BusinessReviewModel> GetReview(Guid facilityId, string month);

    /// <summary>The same review as a PDF file.</summary>
    [QueryMethod("Pdf")]
    Task<ReviewPdfModel> GetPdf(Guid facilityId, string month);

    /// <summary>Emails the review to the facility's managers.</summary>
    [CommandMethod("Email")]
    Task<BusinessReviewEmailModel> EmailReview(Guid facilityId, string month);

    // Internal (no CQRS attribute): the monthly job has no signed-in caller.
    Task<bool> DeliverScheduled(Guid facilityId, LocalDate month);
}

/// <summary>
/// The monthly business review. Reading needs <c>BusinessReviewView</c> and a facility the caller may see. The figures come from the
/// same fact layer and calculators as the analytics, value and executive pages, and the review is facility-safe: bill rate only, no pay cost or margin.
/// The month must not be in the future. The email goes to the facility's active managers through <see cref="INotificationService"/>.
/// </summary>
[ScopedLifetime]
public class BusinessReviewService : ServiceBase, IBusinessReviewService
{
    private const string EmailedAction = "BusinessReviewEmailed";
    private const int TopClinicianCount = 5;
    private const int HighlightCount = 3;

    private readonly IAnalyticsFactSource _facts;
    private readonly IValueService _value;
    private readonly IPdfRenderer _pdf;
    private readonly INotificationService _notifications;
    private readonly IAuditRecorder _audit;

    public BusinessReviewService(IServiceConfiguration serviceConfiguration, IAnalyticsFactSource facts, IValueService value, IPdfRenderer pdf,
        INotificationService notifications, IAuditRecorder audit)
        : base(serviceConfiguration)
    {
        _facts = facts.ThrowIfArgumentNull();
        _value = value.ThrowIfArgumentNull();
        _pdf = pdf.ThrowIfArgumentNull();
        _notifications = notifications.ThrowIfArgumentNull();
        _audit = audit.ThrowIfArgumentNull();
    }

    public async Task<BusinessReviewModel> GetReview(Guid facilityId, string month)
    {
        await RequirePermission(PermissionConstants.BusinessReviewView);
        var facility = await GetVisibleFacility(facilityId);
        return await Build(facility, ParseMonth(facility, month));
    }

    public async Task<ReviewPdfModel> GetPdf(Guid facilityId, string month)
    {
        await RequirePermission(PermissionConstants.BusinessReviewView);
        var facility = await GetVisibleFacility(facilityId);
        var review = await Build(facility, ParseMonth(facility, month));
        var bytes = await _pdf.Render(BusinessReviewDocument.ToPdf(review));
        return new ReviewPdfModel { FileName = $"business-review-{Slug(facility.Name)}-{BusinessReviewMonth.Format(review.Month)}.pdf", Content = bytes };
    }

    public async Task<BusinessReviewEmailModel> EmailReview(Guid facilityId, string month)
    {
        await RequirePermission(PermissionConstants.BusinessReviewView);
        var facility = await GetVisibleFacility(facilityId);
        var review = await Build(facility, ParseMonth(facility, month));
        var recipients = await Deliver(facility, review);
        return new BusinessReviewEmailModel { Recipients = recipients, MonthLabel = review.MonthLabel };
    }

    public async Task<bool> DeliverScheduled(Guid facilityId, LocalDate month)
    {
        var facility = await _context.Facility.AsNoTracking().FirstOrDefaultAsync(x => x.Id == facilityId && x.IsActive);
        if (facility is null) return false;

        // Idempotent: the job runs every hour of the first day, and a facility is told once per month.
        var key = BusinessReviewMonth.Format(month);
        if (await _context.AuditEvent.AsNoTracking().AnyAsync(x => x.Action == EmailedAction && x.FacilityId == facilityId && x.Summary == key))
            return false;

        await Deliver(facility, await Build(facility, month));
        return true;
    }

    private async Task<int> Deliver(DbEntity.Facility facility, BusinessReviewModel review)
    {
        var managers = await _context.FacilityUser.AsNoTracking()
            .Where(x => x.FacilityId == facility.Id && x.AppUser.IsActive && x.AppUser.Role == UserRoleConstants.FacilityManager)
            .Select(x => new { x.AppUserId, x.AppUser.DisplayName, x.AppUser.Email })
            .ToListAsync();

        var subject = $"Your {review.MonthLabel} business review for {facility.Name}";
        var body = string.Join(" ", BusinessReviewDocument.Summary(review)) + " The full review is under Reports in Shift Marketplace.";
        foreach (var manager in managers)
            await _notifications.Send(new NotificationRequest(NotificationKindConstants.BusinessReviewReady, null, manager.AppUserId, null, manager.DisplayName, manager.Email, subject, body));

        await _audit.Record(new AuditEntry(EmailedAction, "BusinessReview", null, facility.Id, BusinessReviewMonth.Format(review.Month)));
        return managers.Count;
    }

    private LocalDate ParseMonth(DbEntity.Facility facility, string month)
    {
        if (!BusinessReviewMonth.TryParse(month, out var first))
            throw new RequestValidationException(nameof(month), "Use a month written like 2026-09.");
        if (first > ValueCalculator.MonthStart(LocalToday(facility)))
            throw new RequestValidationException(nameof(month), "That month has not started yet.");
        return first;
    }

    private async Task<BusinessReviewModel> Build(DbEntity.Facility facility, LocalDate month)
    {
        var today = LocalToday(facility);
        var monthEnd = month.PlusMonths(1).PlusDays(-1);
        var through = monthEnd < today ? monthEnd : today;

        var allShifts = await _facts.LoadShifts(month, monthEnd, facility.Id);
        var shifts = allShifts.Where(x => x.LocalDate <= through).ToList();
        var bookings = await _facts.LoadBookings(shifts.Select(x => x.ShiftId).ToList());
        var baselines = await _value.LoadBaselines(facility.Id);
        var favourites = (await _context.FacilityFavorite.AsNoTracking().Where(x => x.FacilityId == facility.Id).Select(x => x.ClinicianId).ToListAsync()).ToHashSet();

        var unmet = UnmetDemandCalculator.Report(shifts);
        var completed = bookings.Where(x => x.Status == BookingStatusConstants.Completed).ToList();

        return new BusinessReviewModel
        {
            FacilityId = facility.Id,
            FacilityName = facility.Name,
            Month = month,
            MonthLabel = BusinessReviewMonth.Label(month),
            CoversThrough = through,
            IsMonthInProgress = monthEnd > today,
            Fill = FillRateCalculator.Summarise("Month", BusinessReviewMonth.Label(month), shifts),
            // includeMargin: false keeps pay cost and margin out of what a facility can open.
            Spend = FinancialCalculator.Summarise("Month", BusinessReviewMonth.Label(month), shifts, includeMargin: false),
            MedianHoursToFill = TimeToFillCalculator.Distribution("Month", BusinessReviewMonth.Label(month), shifts).MedianHours,
            Savings = ValueCalculator.Savings("Month", month, through, shifts, baselines),
            DisciplinesWithoutBaseline = ValueCalculator.DisciplinesWithoutBaseline(shifts, baselines),
            // The budget view covers the whole month (what is still booked or open counts toward where it ends).
            Budget = await _value.BudgetLines(facility.Id, month, allShifts),
            TopClinicians = completed
                .GroupBy(x => x.ClinicianId)
                .Select(g => new ReviewClinicianModel
                {
                    ClinicianId = g.Key,
                    Name = g.First().ClinicianName,
                    Discipline = g.First().Discipline,
                    Shifts = g.Count(),
                    Hours = Math.Round(g.Sum(x => x.GrossHours - x.UnpaidBreakMinutes / 60m), 1),
                    IsFavorite = favourites.Contains(g.Key),
                })
                .OrderByDescending(x => x.Hours).ThenBy(x => x.Name)
                .Take(TopClinicianCount)
                .ToList(),
            Reliability = ReliabilityCalculator.Summarise("Month", BusinessReviewMonth.Label(month), bookings),
            UnmetDemand = unmet,
            UnmetHighlights = unmet.Cells
                .OrderByDescending(x => x.MissedRevenue).ThenByDescending(x => x.Unfilled)
                .Take(HighlightCount)
                .Select(x => $"{AnalyticsMath.Label(x.DayOfWeek)} {AnalyticsMath.Label(x.ShiftType).ToLowerInvariant()} shifts in {AnalyticsMath.Label(x.UnitType)}: {x.Unfilled} went unfilled, about {BusinessReviewDocument.Money(x.MissedRevenue)} not billed.")
                .ToList(),
        };
    }

    private LocalDate LocalToday(DbEntity.Facility facility)
        => _dateService.CurrentDate.ToLocalDateTime().Date;

    private static string Slug(string name) => new string(name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
}
