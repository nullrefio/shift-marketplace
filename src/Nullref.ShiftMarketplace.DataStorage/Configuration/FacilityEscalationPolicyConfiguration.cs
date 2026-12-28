namespace Nullref.ShiftMarketplace.DataStorage.Configuration;

internal class FacilityEscalationPolicyConfiguration : IEntityTypeConfiguration<FacilityEscalationPolicy>
{
    public void Configure(EntityTypeBuilder<FacilityEscalationPolicy> builder)
    {
        builder.HasOne(x => x.Facility)
               .WithMany()
               .HasForeignKey(x => x.FacilityId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Restrict);

        // Declared fluently because IndexedAttribute(isUnique: true) builds a non-unique index (see FacilityFavoriteConfiguration).
        builder.HasIndex(x => x.FacilityId).IsUnique();
    }
}

internal class FacilityEscalationStepConfiguration : IEntityTypeConfiguration<FacilityEscalationStep>
{
    public void Configure(EntityTypeBuilder<FacilityEscalationStep> builder)
    {
        builder.HasOne(x => x.Facility)
               .WithMany()
               .HasForeignKey(x => x.FacilityId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.FacilityId, x.Action }).IsUnique();
    }
}

internal class ShiftEscalationEventConfiguration : IEntityTypeConfiguration<ShiftEscalationEvent>
{
    public void Configure(EntityTypeBuilder<ShiftEscalationEvent> builder)
    {
        builder.HasOne(x => x.Shift)
               .WithMany()
               .HasForeignKey(x => x.ShiftId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.ShiftId, x.Action }).IsUnique();
    }
}

internal class FloatPoolMemberConfiguration : IEntityTypeConfiguration<FloatPoolMember>
{
    public void Configure(EntityTypeBuilder<FloatPoolMember> builder)
    {
        builder.HasOne(x => x.Facility)
               .WithMany()
               .HasForeignKey(x => x.FacilityId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Clinician)
               .WithMany()
               .HasForeignKey(x => x.ClinicianId)
               .HasPrincipalKey(x => x.Id)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.FacilityId, x.ClinicianId }).IsUnique();
    }
}
