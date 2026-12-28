namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class FacilityBudgetConfiguration : IEntityTypeConfiguration<FacilityBudget>
{
    public void Configure(EntityTypeBuilder<FacilityBudget> builder)
    {
        builder.HasOne(x => x.Facility)
               .WithMany(x => x.FacilityBudgetList)
               .HasForeignKey(x => x.FacilityId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.FacilityUnit)
               .WithMany()
               .HasForeignKey(x => x.FacilityUnitId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Restrict);

        // A null unit counts as a value in a unique index only in Postgres 15+ with NULLS NOT DISTINCT, so the service checks the facility-wide row itself.
        builder.HasIndex(x => new { x.FacilityId, x.FacilityUnitId, x.Month }).IsUnique();
    }
}
