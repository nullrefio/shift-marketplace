namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class ClinicianCredentialSnapshotConfiguration : IEntityTypeConfiguration<ClinicianCredentialSnapshot>
{
    public void Configure(EntityTypeBuilder<ClinicianCredentialSnapshot> builder)
    {
        builder.HasOne(x => x.Clinician)
               .WithMany(x => x.ClinicianCredentialSnapshotList)
               .HasForeignKey(x => x.ClinicianId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);
    }
}
