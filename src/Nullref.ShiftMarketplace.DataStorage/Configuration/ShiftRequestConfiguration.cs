namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class ShiftRequestConfiguration : IEntityTypeConfiguration<ShiftRequest>
{
    public void Configure(EntityTypeBuilder<ShiftRequest> builder)
    {
        builder.HasOne(x => x.Shift)
               .WithMany(x => x.ShiftRequestList)
               .HasForeignKey(x => x.ShiftId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Clinician)
               .WithMany(x => x.ShiftRequestList)
               .HasForeignKey(x => x.ClinicianId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);

        // Unique indexes are declared fluently, with the matching [Indexed] kept for the name and column order:
        // IndexedAttribute(isUnique: true) in Nullref.EFCore.Extensions 2026.922.700 builds a NON-unique index
        // (standards.md section 3 exception; same finding as Timesheets and locumtenens).
        builder.HasIndex(x => new { x.ShiftId, x.ClinicianId }).IsUnique();
    }
}
