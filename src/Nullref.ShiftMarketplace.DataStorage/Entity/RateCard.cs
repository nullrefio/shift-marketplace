namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// Bill and pay rate per facility, discipline and shift type, with effective dates. Defaults for a new shift come from here (decision D8).
/// </summary>
public class RateCard : AuditableEntityBase
{
    /// <summary>This entity has no string columns; the struct is here so every entity declares one (standards.md section 3).</summary>
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "RateCardLookup", columnIndex: 0)]
    public Guid FacilityId { get; set; }

    [Required, EnumConstraint(typeof(DisciplineConstants))]
    [Indexed(name: "RateCardLookup", columnIndex: 1)]
    public DisciplineConstants Discipline { get; set; }

    [Required, EnumConstraint(typeof(ShiftTypeConstants))]
    [Indexed(name: "RateCardLookup", columnIndex: 2)]
    public ShiftTypeConstants ShiftType { get; set; }

    /// <summary>Hourly, billed to the facility.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal BillRate { get; set; }

    /// <summary>Hourly, paid to the clinician.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal PayRate { get; set; }

    [Required]
    public DateOnly EffectiveFrom { get; set; }

    /// <summary>Inclusive. Null for open-ended.</summary>
    public DateOnly? EffectiveTo { get; set; }

    // Navigation properties
    public virtual Facility Facility { get; set; }
}
