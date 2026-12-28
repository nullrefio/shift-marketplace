namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A client facility that posts shifts. A client of the agency, not a tenant (decision D2). Holds the claim mode and the cancellation rules, which are stored data (D9).
/// </summary>
public class Facility : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Name = 200;
        public const int TimeZoneId = 60;
        public const int AddressLine1 = 200;
        public const int City = 100;
        public const int State = 2;
        public const int PostalCode = 10;
        public const int ContactEmail = 254;
        public const int OrientationNote = 500;
        public const int DefaultGeofenceMeters = 400;
        public const int MinGeofenceMeters = 50;
        public const int MaxGeofenceMeters = 5000;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, MaxLength(MaxLengthValues.Name)]
    [Indexed]
    public string Name { get; set; } = string.Empty;

    /// <summary>IANA time-zone id, e.g. America/Chicago. A shift is a pair of instants plus this zone (decision D7).</summary>
    [Required, MaxLength(MaxLengthValues.TimeZoneId)]
    public string TimeZoneId { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.AddressLine1)]
    public string? AddressLine1 { get; set; }

    [MaxLength(MaxLengthValues.City)]
    public string? City { get; set; }

    /// <summary>Two-letter state code: the state whose license a clinician needs for this facility's shifts.</summary>
    [MaxLength(MaxLengthValues.State)]
    [Indexed]
    public string? State { get; set; }

    [MaxLength(MaxLengthValues.PostalCode)]
    public string? PostalCode { get; set; }

    /// <summary>Facility coordinates, from the GeoLocation service (ZIP centroid). Used for "shifts within N miles".</summary>
    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    [MaxLength(MaxLengthValues.ContactEmail)]
    public string? ContactEmail { get; set; }

    /// <summary>Request: the facility picks from the clinicians who asked. InstantBook: first eligible claim wins (decision D4). Default is Request.</summary>
    [Required, EnumConstraint(typeof(ClaimModeConstants))]
    public ClaimModeConstants ClaimMode { get; set; } = ClaimModeConstants.Request;

    /// <summary>A clinician cancelling this close to the start (or less) records a LateCancel reliability event (decision D9).</summary>
    [Required]
    public int ClinicianCancelWindowHours { get; set; } = 24;

    /// <summary>The facility cancelling a filled shift this close to the start (or less) owes the cancellation fee line.</summary>
    [Required]
    public int FacilityCancelWindowHours { get; set; } = 24;

    /// <summary>The configured fee for a late facility cancellation. Zero means no fee.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal FacilityCancelFeeAmount { get; set; } = 0m;

    /// <summary>The platform fee per hour a float pool member works at this facility (decision P8). Set by the agency.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal FloatPoolFeePerHour { get; set; } = 3m;

    /// <summary>When true a shift swap waits for a facility user to approve it; when false it goes through as soon as a colleague takes it.</summary>
    [Required]
    public bool SwapNeedsApproval { get; set; }

    /// <summary>What a clinician working here for the first time is told about orientation.</summary>
    [MaxLength(MaxLengthValues.OrientationNote)]
    public string? OrientationNote { get; set; }

    /// <summary>How close to the facility a clinician has to be to check in without being asked to confirm.</summary>
    [Required]
    public int GeofenceRadiusMeters { get; set; } = MaxLengthValues.DefaultGeofenceMeters;

    /// <summary>How long a new shift is offered to the facility's float pool before it goes to the agency.</summary>
    [Required]
    public int FloatPoolFirstMinutes { get; set; } = 30;

    /// <summary>Minutes after the start a check-in is still on time.</summary>
    [Required]
    public int LateCheckInGraceMinutes { get; set; } = 15;

    [Required]
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual ICollection<FacilityUnit> FacilityUnitList { get; set; } = [];
    public virtual ICollection<FacilityUser> FacilityUserList { get; set; } = [];
    public virtual ICollection<FacilityClinicianBlock> FacilityClinicianBlockList { get; set; } = [];
    public virtual ICollection<FacilityFavorite> FacilityFavoriteList { get; set; } = [];
    public virtual ICollection<RateCard> RateCardList { get; set; } = [];
    public virtual ICollection<FacilityCostBaseline> FacilityCostBaselineList { get; set; } = [];
    public virtual ICollection<FacilityBudget> FacilityBudgetList { get; set; } = [];
    public virtual ICollection<Shift> ShiftList { get; set; } = [];
}
