namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class ClinicianAvailabilityConfiguration : IEntityTypeConfiguration<ClinicianAvailability>
{
    public void Configure(EntityTypeBuilder<ClinicianAvailability> builder)
    {
        builder.HasOne(x => x.Clinician)
               .WithMany(x => x.ClinicianAvailabilityList)
               .HasForeignKey(x => x.ClinicianId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);
    }
}
