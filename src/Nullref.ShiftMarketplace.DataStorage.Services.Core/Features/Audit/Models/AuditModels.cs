using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Paging.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Models;

[ReadOnly(true)]
public class AuditEventModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(MappedField = nameof(DbEntity.AuditEvent.Id), AppendLast = true)]
    public Guid AuditEventId { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    [Sortable(MappedField = nameof(DbEntity.AuditEvent.OccurredTimestamp), IsDefault = true, IsDefaultAsc = false)]
    public LocalDateTime OccurredUtc { get; internal set; }

    public Guid? ActorUserId { get; internal set; }

    /// <summary>The actor's display name when the account still exists.</summary>
    [MaxLength(DbEntity.AppUser.MaxLengthValues.DisplayName)]
    public string? ActorName { get; internal set; }

    [MaxLength(DbEntity.AuditEvent.MaxLengthValues.ActorRole)]
    public string? ActorRole { get; internal set; }

    [Required]
    [MaxLength(DbEntity.AuditEvent.MaxLengthValues.Action)]
    public string Action { get; internal set; } = string.Empty;

    [Required]
    [MaxLength(DbEntity.AuditEvent.MaxLengthValues.EntityType)]
    public string EntityType { get; internal set; } = string.Empty;

    public Guid? EntityId { get; internal set; }

    public Guid? FacilityId { get; internal set; }

    [MaxLength(DbEntity.AuditEvent.MaxLengthValues.Summary)]
    public string? Summary { get; internal set; }
}

/// <summary>Filters and paging for the audit log, newest first. <see cref="From"/> and <see cref="To"/> are UTC dates, both inclusive.</summary>
public class AuditFilterModel : ListFilterModel, IValidatableObject
{
    [LocalDateRange]
    public LocalDate? From { get; set; }

    [LocalDateRange]
    public LocalDate? To { get; set; }

    [MaxLength(DbEntity.AuditEvent.MaxLengthValues.EntityType)]
    public string? EntityType { get; set; }

    public Guid? ActorUserId { get; set; }

    public Guid? FacilityId { get; set; }

    /// <summary>Matches part of the action or the summary.</summary>
    [MaxLength(80)]
    public string? Text { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (From is not null && To is not null && To < From)
            yield return new ValidationResult("The end date is before the start date.", [nameof(To)]);
    }
}
