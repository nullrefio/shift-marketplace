using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class ShiftMessageConfiguration : IEntityTypeConfiguration<ShiftMessage>
{
    public void Configure(EntityTypeBuilder<ShiftMessage> builder)
        => builder.HasOne(x => x.Booking).WithMany().HasForeignKey(x => x.BookingId).HasPrincipalKey(x => x.Id).OnDelete(DeleteBehavior.Restrict);
}
