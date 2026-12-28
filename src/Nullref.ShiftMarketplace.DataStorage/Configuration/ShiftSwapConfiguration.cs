using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class ShiftSwapConfiguration : IEntityTypeConfiguration<ShiftSwap>
{
    public void Configure(EntityTypeBuilder<ShiftSwap> builder)
    {
        builder.HasOne(x => x.Booking).WithMany().HasForeignKey(x => x.BookingId).HasPrincipalKey(x => x.Id).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Shift).WithMany().HasForeignKey(x => x.ShiftId).HasPrincipalKey(x => x.Id).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.OfferedByClinician).WithMany().HasForeignKey(x => x.OfferedByClinicianId).HasPrincipalKey(x => x.Id).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.TakerClinician).WithMany().HasForeignKey(x => x.TakerClinicianId).HasPrincipalKey(x => x.Id).OnDelete(DeleteBehavior.Restrict);

        // One swap in flight (Open = 1, PendingApproval = 2) per booking: the database half of "offer this shift" being safe to press twice.
        builder.HasIndex(x => x.BookingId).IsUnique().HasFilter("status IN (1, 2)");
    }
}

internal class ClinicianFavoriteFacilityConfiguration : IEntityTypeConfiguration<ClinicianFavoriteFacility>
{
    public void Configure(EntityTypeBuilder<ClinicianFavoriteFacility> builder)
    {
        builder.HasOne(x => x.Clinician).WithMany().HasForeignKey(x => x.ClinicianId).HasPrincipalKey(x => x.Id).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Facility).WithMany().HasForeignKey(x => x.FacilityId).HasPrincipalKey(x => x.Id).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ClinicianId, x.FacilityId }).IsUnique();
    }
}
