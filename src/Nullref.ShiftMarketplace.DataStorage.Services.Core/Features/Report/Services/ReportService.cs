using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Report.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Report.Models;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Report.Services;

public interface IReportService
{
    [QueryMethod]
    Task<List<FillRateModel>> ListFillRates(LocalDate fromDate, LocalDate toDate);
    [QueryMethod]
    Task<PaginatedResponseModel<NotificationLogModel, NotificationLogFilterModel>> ListNotifications(NotificationLogFilterModel filter);
    [QueryMethod("GetNotificationSettings")]
    Task<NotificationSettingsModel> GetSettings();
    [CommandMethod("UpdateNotificationSettings")]
    Task<NotificationSettingsModel> UpdateSettings(NotificationSettingsModel model);
}

/// <summary>
/// Agency reporting: fill rates per facility, the notification log, and the notification kill switches (decision D10).
/// The kill switches change the running process's settings only (they are not persisted); a deployment sets them with
/// <c>Notifications__PushEnabled</c> and <c>Notifications__EmailEnabled</c>, and both default to off.
/// </summary>
[ScopedLifetime]
public class ReportService : ServiceBase, IReportService
{
    private readonly NotificationSettings _settings;
    private readonly IAnalyticsFactSource _facts;

    public ReportService(IServiceConfiguration serviceConfiguration, NotificationSettings settings, IAnalyticsFactSource facts)
        : base(serviceConfiguration)
    {
        _facts = facts.ThrowIfArgumentNull();
        _settings = settings.ThrowIfArgumentNull();
    }

    public async Task<List<FillRateModel>> ListFillRates(LocalDate fromDate, LocalDate toDate)
    {
        await RequirePermission(PermissionConstants.ReportView);
        if (toDate < fromDate)
            throw new RequestValidationException(nameof(toDate), "The end date is before the start date.");

        // The fill rate lives in the Analytics slice now; this endpoint keeps its shape and permission and asks the same calculator.
        var facts = await _facts.LoadShifts(fromDate, toDate, null);
        return FillRateCalculator.Report(facts, AnalyticsGroupByConstants.Facility).Rows
            .Select(x => new FillRateModel
            {
                FacilityId = Guid.Parse(x.Key),
                FacilityName = x.Label,
                Posted = x.Posted,
                Open = x.Open,
                Filled = x.Filled,
                Completed = x.Completed,
                Unfilled = x.Unfilled,
                Cancelled = x.Cancelled,
                FillRatePercent = x.FillRatePercent,
            })
            .ToList();
    }

    public async Task<PaginatedResponseModel<NotificationLogModel, NotificationLogFilterModel>> ListNotifications(NotificationLogFilterModel filter)
    {
        filter.Validate();
        await RequirePermission(PermissionConstants.NotificationLogView);

        var query = _context.NotificationLog.AsNoTracking()
            .WhereNotNull(filter.ClinicianId, clinicianId => x => x.ClinicianId == clinicianId)
            .WhereNotNull(filter.ShiftId, shiftId => x => x.ShiftId == shiftId)
            .WhereNotNull(filter.Status, status => x => x.Status == status)
            .WhereNotNull(filter.Channel, channel => x => x.Channel == channel);

        return await query
            .Mapper(filter, x => x.ToModel())
            .ApplySort()
            .ToPagedModel(_context);
    }

    public async Task<NotificationSettingsModel> GetSettings()
    {
        await RequirePermission(PermissionConstants.NotificationLogView);
        return Current();
    }

    public async Task<NotificationSettingsModel> UpdateSettings(NotificationSettingsModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.NotificationSettingsManage);

        _settings.PushEnabled = model.PushEnabled;
        _settings.EmailEnabled = model.EmailEnabled;
        _settings.SmsEnabled = model.SmsEnabled;
        _settings.MaxOffersPerClinicianPerDay = model.MaxOffersPerClinicianPerDay;
        _logger.LogWarning("Notification settings changed: push {Push}, email {Email}, text {Sms}, max offers per day {Max}", _settings.PushEnabled, _settings.EmailEnabled, _settings.SmsEnabled, _settings.MaxOffersPerClinicianPerDay);
        return Current();
    }

    private NotificationSettingsModel Current() => new()
    {
        PushEnabled = _settings.PushEnabled,
        EmailEnabled = _settings.EmailEnabled,
        SmsEnabled = _settings.SmsEnabled,
        MaxOffersPerClinicianPerDay = _settings.MaxOffersPerClinicianPerDay,
    };
}
