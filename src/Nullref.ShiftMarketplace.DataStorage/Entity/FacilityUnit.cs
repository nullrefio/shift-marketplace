namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A unit inside a facility (ICU, ER, Med-Surg...). The unit type drives the default certification requirements and the experience a clinician needs.
/// </summary>
public class FacilityUnit : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Name = 100;
        public const int ArrivalInstructions = 500;
        public const int ParkingNotes = 300;
        public const int ReportToName = 100;
        public const int ReportToPhone = 40;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "FacilityUnitFacilityName", columnIndex: 0, isUnique: true)]
    public Guid FacilityId { get; set; }

    [Required, MaxLength(MaxLengthValues.Name)]
    [Indexed(name: "FacilityUnitFacilityName", columnIndex: 1, isUnique: true)]
    public string Name { get; set; } = string.Empty;

    [Required, EnumConstraint(typeof(UnitTypeConstants))]
    public UnitTypeConstants UnitType { get; set; }

    [Required]
    public bool IsActive { get; set; } = true;

    /// <summary>Where to go and what to bring on arrival; shown on the booked shift and in the confirmation.</summary>
    [MaxLength(MaxLengthValues.ArrivalInstructions)]
    public string? ArrivalInstructions { get; set; }

    [MaxLength(MaxLengthValues.ParkingNotes)]
    public string? ParkingNotes { get; set; }

    /// <summary>Who to ask for on arrival.</summary>
    [MaxLength(MaxLengthValues.ReportToName)]
    public string? ReportToName { get; set; }

    [MaxLength(MaxLengthValues.ReportToPhone)]
    public string? ReportToPhone { get; set; }

    // Navigation properties
    public virtual Facility Facility { get; set; }
    public virtual ICollection<Shift> ShiftList { get; set; } = [];
}
