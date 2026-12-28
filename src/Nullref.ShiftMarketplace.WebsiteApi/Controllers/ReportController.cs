using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Report.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Report.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Report.Queries;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Fill rates, the notification log and the kill switches")]
public class ReportController : AppControllerBase
{
    public ReportController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "report";

    [HttpGet("fill-rate")]
    [HasPermission(PermissionConstants.ReportView)]
    [SwaggerOperation(Summary = "Fill rate per facility over a period")]
    public async Task<ActionResult<List<FillRateModel>>> GetFillRates([FromQuery, Required] NodaTime.LocalDate fromDate, [FromQuery, Required] NodaTime.LocalDate toDate)
        => Ok(await _mediator.Send(new ListFillRatesReportQuery(fromDate, toDate)));

    [HttpGet("notification")]
    [HasPermission(PermissionConstants.NotificationLogView)]
    [SwaggerOperation(Summary = "The notification log")]
    public async Task<ActionResult<PaginatedResponseModel<NotificationLogModel, NotificationLogFilterModel>>> GetNotifications([FromQuery, Required] NotificationLogFilterModel filter)
        => Ok(await _mediator.Send(new ListNotificationsReportQuery(filter)));

    [HttpGet("notification-settings")]
    [HasPermission(PermissionConstants.NotificationLogView)]
    [SwaggerOperation(Summary = "The notification kill switches")]
    public async Task<ActionResult<NotificationSettingsModel>> GetNotificationSettings()
        => Ok(await _mediator.Send(new GetNotificationSettingsReportQuery()));

    [HttpPut("notification-settings")]
    [HasPermission(PermissionConstants.NotificationSettingsManage)]
    [SwaggerOperation(Summary = "Change the kill switches for this process (not persisted)")]
    public async Task<ActionResult<NotificationSettingsModel>> UpdateNotificationSettings([FromBody, Required] NotificationSettingsModel model)
        => Ok(await _mediator.Send(new UpdateNotificationSettingsReportCommand(model)));

    [HttpGet("timesheet-push")]
    [HasPermission(PermissionConstants.ReportView)]
    [SwaggerOperation(Summary = "The queue of completed bookings handed to Timesheets")]
    public async Task<ActionResult<PaginatedResponseModel<TimesheetPushModel, TimesheetPushFilterModel>>> GetTimesheetPushes([FromQuery, Required] TimesheetPushFilterModel paging)
        => Ok(await _mediator.Send(new ListTimesheetPushQuery(paging)));
}
