namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class RateCardConfiguration : IEntityTypeConfiguration<RateCard>
{
    public void Configure(EntityTypeBuilder<RateCard> builder)
    {
        builder.HasOne(x => x.Facility)
               .WithMany(x => x.RateCardList)
               .HasForeignKey(x => x.FacilityId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);
    }
}
