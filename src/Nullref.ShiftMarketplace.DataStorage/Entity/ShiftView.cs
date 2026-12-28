namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>A clinician opened a shift's detail. One row per clinician, shift and day, so the offer funnel counts people, not page loads.</summary>
public class ShiftView : AuditableEntityBase
{
    /// <summary>This entity has no string columns; the struct is here so every entity declares one (standards.md section 3).</summary>
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "ShiftViewClinicianShiftDay", columnIndex: 0, isUnique: true)]
    public Guid ClinicianId { get; set; }

    [Required]
    [Indexed(name: "ShiftViewClinicianShiftDay", columnIndex: 1, isUnique: true)]
    [Indexed(name: "ShiftViewShift", columnIndex: 0)]
    public Guid ShiftId { get; set; }

    /// <summary>The UTC day of the view.</summary>
    [Required]
    [Indexed(name: "ShiftViewClinicianShiftDay", columnIndex: 2, isUnique: true)]
    public DateOnly ViewedOn { get; set; }

    [Required]
    public DateTime ViewedTimestamp { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
    public virtual Shift Shift { get; set; }
}
