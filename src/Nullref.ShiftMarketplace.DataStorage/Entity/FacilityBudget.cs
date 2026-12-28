namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>A month's budget for a facility, for one unit or (with no unit) for the whole facility.</summary>
public class FacilityBudget : AuditableEntityBase
{
    /// <summary>This entity has no string columns; the struct is here so every entity declares one (standards.md section 3).</summary>
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "FacilityBudgetLookup", columnIndex: 0, isUnique: true)]
    public Guid FacilityId { get; set; }

    /// <summary>Null is the facility-wide budget. A unit budget is separate from, not part of, the facility one.</summary>
    [Indexed(name: "FacilityBudgetLookup", columnIndex: 1, isUnique: true)]
    public Guid? FacilityUnitId { get; set; }

    /// <summary>The first day of the month.</summary>
    [Required]
    [Indexed(name: "FacilityBudgetLookup", columnIndex: 2, isUnique: true)]
    public DateOnly Month { get; set; }

    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal Amount { get; set; }

    // Navigation properties
    public virtual Facility Facility { get; set; }
    public virtual FacilityUnit? FacilityUnit { get; set; }
}
