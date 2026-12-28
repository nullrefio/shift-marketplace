namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Services;

/// <summary>What happened, before it is stamped with who and when.</summary>
public sealed record AuditEntry(string Action, string EntityType, Guid? EntityId, Guid? FacilityId, string? Summary);

/// <summary>
/// Writes <c>audit_event</c> rows. The pipeline behaviour calls it for every command; a service calls <see cref="RecordRead"/> for a read that
/// must be traceable (a credential document). <b>Never throws</b>: a failed audit write is logged and does not undo the change it describes
/// (the change is already committed when the behaviour runs).
/// </summary>
public interface IAuditRecorder
{
    Task Record(AuditEntry entry);

    /// <summary>A read worth tracing, such as opening a credential document.</summary>
    Task RecordRead(string entityType, Guid entityId, Guid? facilityId, string summary);
}

[ScopedLifetime]
public class AuditRecorder : ServiceBase, IAuditRecorder
{
    public AuditRecorder(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public Task RecordRead(string entityType, Guid entityId, Guid? facilityId, string summary)
        => Record(new AuditEntry("Read" + entityType, entityType, entityId, facilityId, summary));

    public async Task Record(AuditEntry entry)
    {
        try
        {
            var userId = _userContextService.UserId;
            var actor = userId == Guid.Empty
                ? null
                : await _context.AppUser.AsNoTracking().Where(x => x.Id == userId).Select(x => new { x.Id, x.Role }).FirstOrDefaultAsync();

            _context.AddItem(new DbEntity.AuditEvent
            {
                OccurredTimestamp = _dateService.CurrentDate,
                ActorUserId = actor?.Id,
                ActorRole = actor?.Role.ToString(),
                Action = Trim(entry.Action, DbEntity.AuditEvent.MaxLengthValues.Action)!,
                EntityType = Trim(entry.EntityType, DbEntity.AuditEvent.MaxLengthValues.EntityType)!,
                EntityId = entry.EntityId,
                FacilityId = entry.FacilityId,
                Summary = Trim(entry.Summary, DbEntity.AuditEvent.MaxLengthValues.Summary),
            });
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Audit write failed for {Action}", entry.Action);
        }
    }

    private static string? Trim(string? value, int max) => value is null || value.Length <= max ? value : value[..max];
}
