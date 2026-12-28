namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A clinician in a facility's own float pool (decision P7). Pool members are offered the facility's shifts first and, once booked,
/// are the facility's workers: the booking carries <see cref="WorkerSourceConstants.FacilityFloatPool"/>. One row per facility and clinician;
/// leaving the pool sets <see cref="ActiveTo"/>, and joining again clears it.
/// </summary>
public class FloatPoolMember : AuditableEntityBase
{
    /// <summary>This entity has no string columns; the struct is here so every entity declares one (standards.md section 3).</summary>
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "FloatPoolMemberPair", columnIndex: 0, isUnique: true)]
    public Guid FacilityId { get; set; }

    [Required]
    [Indexed(name: "FloatPoolMemberPair", columnIndex: 1, isUnique: true)]
    public Guid ClinicianId { get; set; }

    /// <summary>The units the member usually works (jsonb). Empty means any unit of the facility.</summary>
    [Required]
    public List<Guid> HomeUnitIds { get; set; } = [];

    /// <summary>First day in the pool, a calendar date.</summary>
    [Required]
    public DateOnly ActiveFrom { get; set; }

    /// <summary>The last day in the pool; null while they are in it.</summary>
    public DateOnly? ActiveTo { get; set; }

    // Navigation properties
    public virtual Facility Facility { get; set; }
    public virtual Clinician Clinician { get; set; }
}
