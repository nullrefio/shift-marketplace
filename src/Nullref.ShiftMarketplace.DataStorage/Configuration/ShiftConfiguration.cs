namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class ShiftConfiguration : IEntityTypeConfiguration<Shift>
{
    public void Configure(EntityTypeBuilder<Shift> builder)
    {
        builder.HasOne(x => x.Facility)
               .WithMany(x => x.ShiftList)
               .HasForeignKey(x => x.FacilityId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.FacilityUnit)
               .WithMany(x => x.ShiftList)
               .HasForeignKey(x => x.FacilityUnitId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);

        builder.PropertyJsonNeverNull(x => x.RequiredCertifications);
    }
}
