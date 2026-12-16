using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class WingConfiguration : IEntityTypeConfiguration<Wing>
{
    public void Configure(EntityTypeBuilder<Wing> builder)
    {
        builder.ToTable("Wings");

        builder.HasKey(x => x.WingId);

        builder.HasAlternateKey(x => new { x.TenantId, x.BranchId, x.WingId });

        builder.Property(x => x.WingName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property<string>("NormalizedWingName")
            .HasComputedColumnSql(
                HostelNameNormalizer.PostgresComputedColumnSql.Replace(
                    "\"HostelName\"",
                    "\"WingName\"",
                    StringComparison.Ordinal),
                stored: true);

        builder.Property(x => x.WingCode)
            .HasMaxLength(50);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(x => new { x.TenantId, x.BranchId })
            .HasPrincipalKey(branch => new { branch.TenantId, branch.BranchId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex("TenantId", "BranchId", "NormalizedWingName")
            .IsUnique()
            .HasDatabaseName("UX_Wings_TenantId_BranchId_NormalizedWingName");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.WingCode })
            .IsUnique()
            .HasFilter("\"WingCode\" IS NOT NULL")
            .HasDatabaseName("UX_Wings_TenantId_BranchId_WingCode");
    }
}
