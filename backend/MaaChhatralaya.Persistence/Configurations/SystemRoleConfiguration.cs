using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Persistence.Configurations;

public class SystemRoleConfiguration : IEntityTypeConfiguration<SystemRole>
{
    public void Configure(EntityTypeBuilder<SystemRole> builder)
    {
        builder.ToTable("system_roles");

        builder.HasKey(x => x.RoleId);

        builder.Property(x => x.RoleCode)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.RoleName)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.RoleCode })
            .IsUnique()
            .HasFilter("\"TenantId\" IS NOT NULL");
    }
}