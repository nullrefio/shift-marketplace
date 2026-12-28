namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class ReliabilityEventConfiguration : IEntityTypeConfiguration<ReliabilityEvent>
{
    public void Configure(EntityTypeBuilder<ReliabilityEvent> builder)
    {
        builder.HasOne(x => x.Clinician)
               .WithMany(x => x.ReliabilityEventList)
               .HasForeignKey(x => x.ClinicianId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Booking)
               .WithMany(x => x.ReliabilityEventList)
               .HasForeignKey(x => x.BookingId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);
    }
}
