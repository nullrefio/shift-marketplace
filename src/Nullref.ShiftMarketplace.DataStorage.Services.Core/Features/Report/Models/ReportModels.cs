using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Paging.Models;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Report.Models;

/// <summary>How well one facility's shifts were filled over a period. Fill rate is filled-or-worked over shifts that were posted and are now settled.</summary>
[ReadOnly(true)]
public class FillRateModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid FacilityId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    public string FacilityName { get; internal set; } = string.Empty;

    [Required]
    public int Posted { get; internal set; }

    [Required]
    public int Open { get; internal set; }

    [Required]
    public int Filled { get; internal set; }

    [Required]
    public int Completed { get; internal set; }

    [Required]
    public int Unfilled { get; internal set; }

    [Required]
    public int Cancelled { get; internal set; }

    /// <summary>0-100. Null when no posted shift has settled yet.</summary>
    public decimal? FillRatePercent { get; internal set; }
}

[ReadOnly(true)]
public class NotificationLogModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(MappedField = nameof(DbEntity.NotificationLog.Id), AppendLast = true)]
    public Guid NotificationLogId { get; internal set; }

    public Guid? ClinicianId { get; internal set; }

    public Guid? ShiftId { get; internal set; }

    /// <summary>The full message this attempt wrote to the outbox, when it got that far.</summary>
    public Guid? OutboxMessageId { get; internal set; }

    [Required]
    [EnumDataType(typeof(NotificationKindConstants))]
    public NotificationKindConstants Kind { get; internal set; }

    [Required]
    [EnumDataType(typeof(NotificationChannelConstants))]
    public NotificationChannelConstants Channel { get; internal set; }

    [Required]
    [EnumDataType(typeof(NotificationStatusConstants))]
    public NotificationStatusConstants Status { get; internal set; }

    [MaxLength(DbEntity.NotificationLog.MaxLengthValues.Reason)]
    public string? Reason { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    [Sortable(MappedField = nameof(DbEntity.NotificationLog.SentTimestamp), IsDefault = true, IsDefaultAsc = false)]
    public LocalDateTime SentUtc { get; internal set; }
}

/// <summary>Filter and paging for the notification log, newest first.</summary>
public class NotificationLogFilterModel : ListFilterModel
{
    public Guid? ClinicianId { get; set; }

    public Guid? ShiftId { get; set; }

    [EnumDataType(typeof(NotificationStatusConstants))]
    public NotificationStatusConstants? Status { get; set; }

    [EnumDataType(typeof(NotificationChannelConstants))]
    public NotificationChannelConstants? Channel { get; set; }
}

public class NotificationSettingsModel : IValidatableObject, IModel
{
    /// <summary>Send push notifications. Off by default.</summary>
    [Required]
    public bool PushEnabled { get; set; }

    /// <summary>Send email notifications. Off by default.</summary>
    [Required]
    public bool EmailEnabled { get; set; }

    /// <summary>Send text messages. Off by default.</summary>
    [Required]
    public bool SmsEnabled { get; set; }

    [Required]
    [Range(1, 100)]
    public int MaxOffersPerClinicianPerDay { get; set; } = 5;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
