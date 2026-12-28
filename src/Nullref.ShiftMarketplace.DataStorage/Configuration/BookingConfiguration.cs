namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.HasOne(x => x.Shift)
               .WithMany(x => x.BookingList)
               .HasForeignKey(x => x.ShiftId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Clinician)
               .WithMany(x => x.BookingList)
               .HasForeignKey(x => x.ClinicianId)
               .HasPrincipalKey(x => x.Id)
               // Restrict: historical facts. ContextBase forces Restrict on every FK anyway; dependents are deleted explicitly in the service.
               .OnDelete(DeleteBehavior.Restrict);

        // Fluent HasIndex is allowed for a filtered index (standards.md section 3 exception (a)): one active
        // booking per shift (decision D6). Status values 1, 2, 3 are Confirmed, CheckedIn, Completed
        // (BookingStatusConstants); a cancelled or no-show booking frees the shift to be booked again.
        builder.HasIndex(x => x.ShiftId)
               .IsUnique()
               .HasFilter("status IN (1, 2, 3)");
    }
}
