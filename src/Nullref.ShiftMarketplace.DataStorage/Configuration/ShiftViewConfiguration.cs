namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class ShiftViewConfiguration : IEntityTypeConfiguration<ShiftView>
{
    public void Configure(EntityTypeBuilder<ShiftView> builder)
    {
        builder.HasOne(x => x.Shift)
               .WithMany(x => x.ShiftViewList)
               .HasForeignKey(x => x.ShiftId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Clinician)
               .WithMany(x => x.ShiftViewList)
               .HasForeignKey(x => x.ClinicianId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Restrict);

        // One row per clinician, shift and day (see FacilityFavoriteConfiguration for why the unique index is declared here too).
        builder.HasIndex(x => new { x.ClinicianId, x.ShiftId, x.ViewedOn }).IsUnique();
    }
}
