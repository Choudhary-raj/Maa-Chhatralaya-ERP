using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Persistence.Configurations;

public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants");

        builder.HasKey(x => x.TenantId);

        builder.Property(x => x.TenantCode)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.OrganizationName)
            .HasMaxLength(200)
            .IsRequired();
    }
}