using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class FloorConfiguration : IEntityTypeConfiguration<Floor>
{
    public void Configure(EntityTypeBuilder<Floor> builder)
    {
        builder.ToTable("Floors");

        builder.HasKey(x => x.FloorId);

        builder.HasAlternateKey(x => new { x.TenantId, x.BranchId, x.FloorId });

        builder.Property(x => x.FloorName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(x => new { x.TenantId, x.BranchId })
            .HasPrincipalKey(branch => new { branch.TenantId, branch.BranchId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Wing>()
            .WithMany()
            .HasForeignKey(x => new { x.TenantId, x.BranchId, x.WingId })
            .HasPrincipalKey(wing => new { wing.TenantId, wing.BranchId, wing.WingId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.WingId, x.FloorNumber })
            .IsUnique()
            .HasFilter("\"WingId\" IS NOT NULL")
            .HasDatabaseName("UX_Floors_TenantId_BranchId_WingId_FloorNumber");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.FloorNumber })
            .IsUnique()
            .HasFilter("\"WingId\" IS NULL")
            .HasDatabaseName("UX_Floors_TenantId_BranchId_FloorNumber_NoWing");
    }
}
