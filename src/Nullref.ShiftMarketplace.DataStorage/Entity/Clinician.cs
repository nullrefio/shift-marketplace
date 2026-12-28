namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A nurse or therapist who claims shifts. Employed as W-2 per diem staff (decision D1). May or may not have a sign-in account.
/// </summary>
public class Clinician : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int FirstName = 100;
        public const int LastName = 100;
        public const int Email = 254;
        public const int Phone = 40;
        public const int PayoutDestination = 100;
        public const int Npi = 10;
        public const int HomePostalCode = 10;
        public const int HomeState = 2;
        public const int TimeZoneId = 60;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    /// <summary>The sign-in account, when the clinician has one. One account per clinician.</summary>
    [Indexed(name: "ClinicianAppUserId", columnIndex: 0, isUnique: true)]
    public Guid? AppUserId { get; set; }

    [Required, MaxLength(MaxLengthValues.FirstName)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.LastName)]
    [Indexed]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.Email)]
    public string? Email { get; set; }

    [MaxLength(MaxLengthValues.Phone)]
    public string? Phone { get; set; }

    /// <summary>Where instant pay goes, as the clinician sees it ("Debit card ending 4242"). The card itself is held by the payout provider (stub PAYOUT-PROVIDER).</summary>
    /// <summary>When the clinician finished the onboarding wizard; null until then.</summary>
    public DateTime? OnboardedTimestamp { get; set; }

    [Required, MaxLength(MaxLengthValues.PayoutDestination)]
    public string PayoutDestination { get; set; } = "Debit card ending 4242";

    /// <summary>
    /// The clinician agreed to text messages (the current state; the history is in <c>contact_consent</c>). No SMS is sent while false.
    /// </summary>
    [Required]
    public bool SmsOptedIn { get; set; }

    /// <summary>National Provider Identifier, ten digits.</summary>
    [MaxLength(MaxLengthValues.Npi)]
    [Indexed(name: "ClinicianNpi", columnIndex: 0)]
    public string? Npi { get; set; }

    /// <summary>Decides which shifts a clinician can see.</summary>
    [Required, EnumConstraint(typeof(DisciplineConstants))]
    [Indexed]
    public DisciplineConstants Discipline { get; set; } = DisciplineConstants.Unknown;

    /// <summary>Always W2 in the proof of concept (docs/worker-model.md).</summary>
    [Required, EnumConstraint(typeof(WorkerTypeConstants))]
    public WorkerTypeConstants WorkerType { get; set; } = WorkerTypeConstants.W2;

    [MaxLength(MaxLengthValues.HomePostalCode)]
    public string? HomePostalCode { get; set; }

    /// <summary>Two-letter state code of the primary residence: the home state of a multistate (compact) license.</summary>
    [MaxLength(MaxLengthValues.HomeState)]
    public string? HomeState { get; set; }

    public double? HomeLatitude { get; set; }

    public double? HomeLongitude { get; set; }

    /// <summary>How far from home the clinician will travel for a shift.</summary>
    [Required]
    public int TravelRadiusMiles { get; set; } = 25;

    /// <summary>IANA zone the clinician's availability windows are written in.</summary>
    [Required, MaxLength(MaxLengthValues.TimeZoneId)]
    public string TimeZoneId { get; set; } = "America/New_York";

    /// <summary>0-100, recalculated from reliability events and ratings in one service method.</summary>
    [Required]
    public decimal ReliabilityScore { get; set; } = 100m;

    [Required]
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual AppUser? AppUser { get; set; }
    public virtual ICollection<ClinicianUnitExperience> ClinicianUnitExperienceList { get; set; } = [];
    public virtual ICollection<ClinicianAvailability> ClinicianAvailabilityList { get; set; } = [];
    public virtual ICollection<ClinicianCredentialSnapshot> ClinicianCredentialSnapshotList { get; set; } = [];
    public virtual ICollection<FacilityClinicianBlock> FacilityClinicianBlockList { get; set; } = [];
    public virtual ICollection<FacilityFavorite> FacilityFavoriteList { get; set; } = [];
    public virtual ICollection<ShiftRequest> ShiftRequestList { get; set; } = [];
    public virtual ICollection<Booking> BookingList { get; set; } = [];
    public virtual ICollection<ReliabilityEvent> ReliabilityEventList { get; set; } = [];
    public virtual ICollection<ShiftView> ShiftViewList { get; set; } = [];
    public virtual ICollection<NotificationLog> NotificationLogList { get; set; } = [];
}
