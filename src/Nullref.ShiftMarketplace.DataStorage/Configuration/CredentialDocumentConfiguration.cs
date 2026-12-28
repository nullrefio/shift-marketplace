using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class CredentialDocumentConfiguration : IEntityTypeConfiguration<CredentialDocument>
{
    public void Configure(EntityTypeBuilder<CredentialDocument> builder)
    {
        builder.HasOne(x => x.Clinician).WithMany().HasForeignKey(x => x.ClinicianId).HasPrincipalKey(x => x.Id).OnDelete(DeleteBehavior.Restrict);
    }
}
