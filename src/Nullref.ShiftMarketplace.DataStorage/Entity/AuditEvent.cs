namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// One thing a person did that changed (or, for credential documents, read) something that matters: a booking, shift, rate,
/// credential, sign-off, consent or setting. Append-only: <see cref="DataContext"/> refuses to update or delete a row.
/// Holds ids and a short summary only, never the request body, so the log carries no personal data of its own.
/// </summary>
public class AuditEvent : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Action = 80;
        public const int EntityType = 60;
        public const int Summary = 300;
        public const int ActorRole = 40;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public DateTime OccurredTimestamp { get; set; }

    /// <summary>The account that acted. A bare id with no FK: the log must outlive the account.</summary>
    [Indexed]
    public Guid? ActorUserId { get; set; }

    [MaxLength(MaxLengthValues.ActorRole)]
    public string? ActorRole { get; set; }

    /// <summary>The command or read that ran, for example <c>CancelByClinicianBookingCommand</c>.</summary>
    [Required, MaxLength(MaxLengthValues.Action)]
    [Indexed]
    public string Action { get; set; } = string.Empty;

    /// <summary>The feature the action belongs to: Booking, Shift, RateCard, Credential...</summary>
    [Required, MaxLength(MaxLengthValues.EntityType)]
    [Indexed]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>The first id the command carried or returned, when there is one.</summary>
    public Guid? EntityId { get; set; }

    [Indexed]
    public Guid? FacilityId { get; set; }

    [MaxLength(MaxLengthValues.Summary)]
    public string? Summary { get; set; }
}
