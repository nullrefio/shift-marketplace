using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Outbox.Utilities;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Outbox.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Outbox.Services;

public interface IOutboxService
{
    /// <summary>Any message in the outbox, for the notification log's "View message".</summary>
    [QueryMethod("Get")]
    Task<OutboxMessageModel> GetMessage(Guid outboxMessageId);

    [QueryMethod("ListForClinician")]
    Task<PaginatedResponseModel<OutboxSummaryModel, OutboxFilterModel>> ListClinicianMessages(Guid clinicianId, OutboxFilterModel filter);

    [QueryMethod("GetForClinician")]
    Task<OutboxMessageModel> GetClinicianMessage(Guid clinicianId, Guid outboxMessageId);
}

/// <summary>
/// Reads <c>notification_outbox</c>: what was sent, in full. Staff with <c>NotificationLogView</c> read any
/// message; a clinician reads only their own (<c>RequireClinicianAccess</c>).
/// </summary>
[ScopedLifetime]
public class OutboxService : ServiceBase, IOutboxService
{
    public OutboxService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<OutboxMessageModel> GetMessage(Guid outboxMessageId)
    {
        await RequirePermission(PermissionConstants.NotificationLogView);
        var row = await _context.NotificationOutbox.AsNoTracking().FirstOrDefaultAsync(x => x.Id == outboxMessageId).ThrowIfNotFoundAsync(nameof(_context.NotificationOutbox));
        return row.ToModel();
    }

    public async Task<PaginatedResponseModel<OutboxSummaryModel, OutboxFilterModel>> ListClinicianMessages(Guid clinicianId, OutboxFilterModel filter)
    {
        filter.Validate();
        await RequireClinicianAccess(clinicianId, write: false);

        var query = _context.NotificationOutbox.AsNoTracking().Where(x => x.ClinicianId == clinicianId)
            .WhereNotNull(filter.Channel, channel => x => x.Channel == channel)
            .WhereNotNull(filter.Status, status => x => x.Status == status);

        return await query
            .Mapper(filter, x => x.ToListModel())
            .ApplySort()
            .ToPagedModel(_context);
    }

    public async Task<OutboxMessageModel> GetClinicianMessage(Guid clinicianId, Guid outboxMessageId)
    {
        await RequireClinicianAccess(clinicianId, write: false);
        var row = await _context.NotificationOutbox.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == outboxMessageId && x.ClinicianId == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.NotificationOutbox));
        return row.ToModel();
    }
}
