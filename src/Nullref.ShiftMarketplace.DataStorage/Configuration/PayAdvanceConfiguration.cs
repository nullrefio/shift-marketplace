using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class PayAdvanceConfiguration : IEntityTypeConfiguration<PayAdvance>
{
    public void Configure(EntityTypeBuilder<PayAdvance> builder)
    {
        builder.HasOne(x => x.Clinician)
               .WithMany()
               .HasForeignKey(x => x.ClinicianId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

internal class PayAdvanceBookingConfiguration : IEntityTypeConfiguration<PayAdvanceBooking>
{
    public void Configure(EntityTypeBuilder<PayAdvanceBooking> builder)
    {
        builder.HasOne(x => x.PayAdvance)
               .WithMany(x => x.BookingList)
               .HasForeignKey(x => x.PayAdvanceId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Booking)
               .WithMany()
               .HasForeignKey(x => x.BookingId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.BookingId).IsUnique();
    }
}
