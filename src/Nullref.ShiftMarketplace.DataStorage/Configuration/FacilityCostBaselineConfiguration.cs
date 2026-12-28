namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class FacilityCostBaselineConfiguration : IEntityTypeConfiguration<FacilityCostBaseline>
{
    public void Configure(EntityTypeBuilder<FacilityCostBaseline> builder)
    {
        builder.HasOne(x => x.Facility)
               .WithMany(x => x.FacilityCostBaselineList)
               .HasForeignKey(x => x.FacilityId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.FacilityId, x.Discipline, x.EffectiveFrom }).IsUnique();
    }
}
