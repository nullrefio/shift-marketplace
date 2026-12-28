using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Utilities;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Services;

public interface IAuditService
{
    [QueryMethod("List")]
    Task<PaginatedResponseModel<AuditEventModel, AuditFilterModel>> ListEvents(AuditFilterModel filter);

    /// <summary>Every event the filter matches (at most <see cref="AuditService.MaxExportRows"/>), as a CSV file. Paging is ignored.</summary>
    [QueryMethod("Export")]
    Task<CsvFileModel> ExportEvents(AuditFilterModel filter);
}

/// <summary>
/// Reads the append-only audit log. Admin and AccountManager only (<c>AuditView</c>). Writing is
/// <see cref="IAuditRecorder"/>; nothing here updates or deletes a row.
/// </summary>
[ScopedLifetime]
public class AuditService : ServiceBase, IAuditService
{
    public const int MaxExportRows = 50_000;

    public AuditService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<PaginatedResponseModel<AuditEventModel, AuditFilterModel>> ListEvents(AuditFilterModel filter)
    {
        filter.Validate();
        await RequirePermission(PermissionConstants.AuditView);

        var page = await Filtered(filter)
            .Mapper(filter, x => x.ToListModel())
            .ApplySort()
            .ToPagedModel(_context);

        // One lookup for the whole page, not one per row.
        var actorIds = page.Items.Where(x => x.ActorUserId != null).Select(x => x.ActorUserId!.Value).Distinct().ToList();
        var names = await _context.AppUser.AsNoTracking().Where(x => actorIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.DisplayName);
        foreach (var item in page.Items)
            item.ActorName = item.ActorUserId is { } actorId && names.TryGetValue(actorId, out var name) ? name : null;
        return page;
    }

    public async Task<CsvFileModel> ExportEvents(AuditFilterModel filter)
    {
        filter.Validate();
        await RequirePermission(PermissionConstants.AuditView);

        var rows = await Filtered(filter)
            .OrderByDescending(x => x.OccurredTimestamp).ThenBy(x => x.Id)
            .Take(MaxExportRows)
            .Select(x => new
            {
                x.OccurredTimestamp, x.ActorRole, x.Action, x.EntityType, x.EntityId, x.FacilityId, x.Summary,
                Actor = _context.AppUser.Where(u => u.Id == x.ActorUserId).Select(u => u.DisplayName).FirstOrDefault(),
            })
            .ToListAsync();

        var csv = new CsvWriter().Row("When (UTC)", "Who", "Role", "What", "Area", "Record", "Facility", "Summary");
        foreach (var r in rows)
            csv.Row(r.OccurredTimestamp.ToString("yyyy-MM-dd HH:mm:ss"), r.Actor, r.ActorRole, r.Action, r.EntityType, r.EntityId?.ToString(), r.FacilityId?.ToString(), r.Summary);

        return new CsvFileModel { FileName = $"audit-{_dateService.CurrentDate:yyyyMMdd}.csv", Content = csv.ToBytes() };
    }

    private IQueryable<DbEntity.AuditEvent> Filtered(AuditFilterModel filter)
    {
        // The text search goes through WhereContainsCi (ILIKE over a "C"-collated column): the context's case-insensitive ICU collation is
        // non-deterministic, and Postgres refuses LIKE on it (standards.md section 11), so no ToLower() on the column either.
        return _context.AuditEvent.AsNoTracking()
            .WhereNotNull(filter.From, fromDate => x => x.OccurredTimestamp >= fromDate.AtMidnight().ToDateTimeUnspecified())
            .WhereNotNull(filter.To, toDate => x => x.OccurredTimestamp < toDate.PlusDays(1).AtMidnight().ToDateTimeUnspecified())
            .WhereNotNullOrEmpty(filter.EntityType?.Trim(), entityType => x => x.EntityType == entityType)
            .WhereNotNull(filter.ActorUserId, actorUserId => x => x.ActorUserId == actorUserId)
            .WhereNotNull(filter.FacilityId, facilityId => x => x.FacilityId == facilityId)
            .WhereContainsCi(_context.Database, filter.Text?.Trim(), x => x.Action, x => x.Summary);
    }
}
