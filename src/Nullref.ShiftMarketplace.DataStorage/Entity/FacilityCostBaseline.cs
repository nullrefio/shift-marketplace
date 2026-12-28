namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// What a facility says its alternative would cost per hour for a discipline (a traditional agency rate or its overtime rate), from an effective date
/// until the next row for the same facility and discipline (decision P4). Savings are measured against this; with none entered there are none.
/// </summary>
public class FacilityCostBaseline : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Label = 60;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "FacilityCostBaselineLookup", columnIndex: 0, isUnique: true)]
    public Guid FacilityId { get; set; }

    [Required, EnumConstraint(typeof(DisciplineConstants))]
    [Indexed(name: "FacilityCostBaselineLookup", columnIndex: 1, isUnique: true)]
    public DisciplineConstants Discipline { get; set; }

    /// <summary>The first day this baseline applies, a facility-local date.</summary>
    [Required]
    [Indexed(name: "FacilityCostBaselineLookup", columnIndex: 2, isUnique: true)]
    public DateOnly EffectiveFrom { get; set; }

    /// <summary>Hourly cost of the alternative.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal HourlyCost { get; set; }

    /// <summary>What the figure is, for example "Agency rate" or "Overtime".</summary>
    [Required, MaxLength(MaxLengthValues.Label)]
    public string Label { get; set; } = string.Empty;

    // Navigation properties
    public virtual Facility Facility { get; set; }
}
