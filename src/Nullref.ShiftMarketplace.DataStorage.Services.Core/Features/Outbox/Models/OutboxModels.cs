using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Paging.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Outbox.Models;

/// <summary>One line in a message list: enough to recognise it, not the whole body.</summary>
[ReadOnly(true)]
public class OutboxSummaryModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(MappedField = nameof(DbEntity.NotificationOutbox.Id), AppendLast = true)]
    public Guid OutboxMessageId { get; internal set; }

    [Required]
    [EnumDataType(typeof(NotificationKindConstants))]
    public NotificationKindConstants Kind { get; internal set; }

    [Required]
    [EnumDataType(typeof(NotificationChannelConstants))]
    public NotificationChannelConstants Channel { get; internal set; }

    [Required]
    [EnumDataType(typeof(NotificationStatusConstants))]
    public NotificationStatusConstants Status { get; internal set; }

    [MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.Subject)]
    public string? Subject { get; internal set; }

    /// <summary>The first part of the text.</summary>
    [Required, MaxLength(200)]
    public string Preview { get; internal set; } = string.Empty;

    public Guid? ShiftId { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    [Sortable(MappedField = nameof(DbEntity.NotificationOutbox.QueuedTimestamp), IsDefault = true, IsDefaultAsc = false)]
    public LocalDateTime QueuedUtc { get; internal set; }
}

/// <summary>A message in full, as the recipient got it.</summary>
[ReadOnly(true)]
public class OutboxMessageModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid OutboxMessageId { get; internal set; }

    public Guid? ClinicianId { get; internal set; }

    public Guid? ShiftId { get; internal set; }

    [Required]
    [EnumDataType(typeof(NotificationKindConstants))]
    public NotificationKindConstants Kind { get; internal set; }

    [Required]
    [EnumDataType(typeof(NotificationChannelConstants))]
    public NotificationChannelConstants Channel { get; internal set; }

    [Required]
    [EnumDataType(typeof(NotificationStatusConstants))]
    public NotificationStatusConstants Status { get; internal set; }

    [Required, MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.ToAddress)]
    public string ToAddress { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.Subject)]
    public string? Subject { get; internal set; }

    [Required, MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.BodyText)]
    public string BodyText { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.BodyHtml)]
    public string? BodyHtml { get; internal set; }

    [MaxLength(DbEntity.NotificationOutbox.MaxLengthValues.ProviderMessageId)]
    public string? ProviderMessageId { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime QueuedUtc { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? SentUtc { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? DeliveredUtc { get; internal set; }

    /// <summary>When a held message (a text overnight) will go.</summary>
    [LocalDateTimeRange]
    public LocalDateTime? NotBeforeUtc { get; internal set; }
}

/// <summary>Filter and paging for a message list, newest first.</summary>
public class OutboxFilterModel : ListFilterModel
{
    [EnumDataType(typeof(NotificationChannelConstants))]
    public NotificationChannelConstants? Channel { get; set; }

    [EnumDataType(typeof(NotificationStatusConstants))]
    public NotificationStatusConstants? Status { get; set; }
}
