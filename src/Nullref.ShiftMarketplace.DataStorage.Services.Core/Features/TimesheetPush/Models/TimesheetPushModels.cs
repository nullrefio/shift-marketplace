using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Paging.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Models;

[ReadOnly(true)]
public class TimesheetPushModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(MappedField = nameof(DbEntity.TimesheetPush.Id), AppendLast = true)]
    public Guid PushId { get; internal set; }

    [Required]
    public Guid BookingId { get; internal set; }

    [Required]
    [EnumDataType(typeof(TimesheetPushStatusConstants))]
    [Sortable]
    public TimesheetPushStatusConstants Status { get; internal set; }

    [MaxLength(DbEntity.TimesheetPush.MaxLengthValues.ExternalId)]
    public string? ExternalId { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    [Sortable(MappedField = nameof(DbEntity.TimesheetPush.CreatedTimestamp), IsDefault = true, IsDefaultAsc = false)]
    public LocalDateTime CreatedUtc { get; internal set; }

    [Required]
    public int AttemptCount { get; internal set; }

    [MaxLength(DbEntity.TimesheetPush.MaxLengthValues.LastError)]
    public string? LastError { get; internal set; }
}

/// <summary>Paging for the Timesheets hand-off queue, newest first.</summary>
public class TimesheetPushFilterModel : ListFilterModel
{
}
