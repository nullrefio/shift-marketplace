namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class ShiftRatingConfiguration : IEntityTypeConfiguration<ShiftRating>
{
    public void Configure(EntityTypeBuilder<ShiftRating> builder)
    {
        builder.HasOne(x => x.Booking)
               .WithMany(x => x.ShiftRatingList)
               .HasForeignKey(x => x.BookingId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);

        // Unique indexes are declared fluently, with the matching [Indexed] kept for the name and column order:
        // IndexedAttribute(isUnique: true) in Nullref.EFCore.Extensions 2026.922.700 builds a NON-unique index
        // (standards.md section 3 exception; same finding as Timesheets and locumtenens).
        builder.HasIndex(x => new { x.BookingId, x.RatedParty }).IsUnique();
    }
}
