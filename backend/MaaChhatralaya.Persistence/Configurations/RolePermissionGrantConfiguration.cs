using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class RolePermissionGrantConfiguration : IEntityTypeConfiguration<RolePermissionGrant>
{
    public void Configure(EntityTypeBuilder<RolePermissionGrant> builder)
    {
        builder.ToTable("RolePermissionGrants");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.PermissionCode).HasMaxLength(100).IsRequired();
        builder.HasIndex(item => new { item.RoleId, item.PermissionCode })
            .IsUnique().HasFilter("\"TenantId\" IS NULL");
        builder.HasIndex(item => new { item.TenantId, item.RoleId, item.PermissionCode })
            .IsUnique().HasFilter("\"TenantId\" IS NOT NULL");
        builder.HasOne<SystemRole>().WithMany().HasForeignKey(item => item.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(item => item.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
