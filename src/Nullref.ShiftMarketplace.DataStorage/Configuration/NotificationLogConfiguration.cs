namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class NotificationLogConfiguration : IEntityTypeConfiguration<NotificationLog>
{
    public void Configure(EntityTypeBuilder<NotificationLog> builder)
    {
        builder.HasOne(x => x.Clinician)
               .WithMany(x => x.NotificationLogList)
               .HasForeignKey(x => x.ClinicianId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Shift)
               .WithMany(x => x.NotificationLogList)
               .HasForeignKey(x => x.ShiftId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);
    }
}
