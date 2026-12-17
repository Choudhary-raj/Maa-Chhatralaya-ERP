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

        // TenantId is also part of the foreign key below, which would otherwise stop its generation.
        builder.Property(x => x.TenantId)
            .ValueGeneratedOnAdd()
            .UseIdentityByDefaultColumn();

        // The composite key makes another tenant's user impossible at the database level.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => new { x.TenantId, x.PrimaryAdminUserId })
            .HasPrincipalKey(x => new { x.TenantId, x.UserId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.TenantCode)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.OrganizationName)
            .HasMaxLength(200)
            .IsRequired();
    }
}