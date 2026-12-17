using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Persistence.Configurations;

public class HostelConfiguration
    : IEntityTypeConfiguration<Hostel>
{
    public void Configure(
        EntityTypeBuilder<Hostel> builder)
    {
        builder.ToTable("Hostels");

        builder.HasKey(x => x.HostelId);

        builder.HasAlternateKey(x => new { x.TenantId, x.HostelId });

        builder.Property(x => x.HostelName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property<string>("NormalizedHostelName")
            .HasComputedColumnSql(
                HostelNameNormalizer.PostgresComputedColumnSql,
                stored: true);

        builder.HasIndex("TenantId", "NormalizedHostelName")
            .IsUnique()
            .HasDatabaseName("UX_Hostels_TenantId_NormalizedHostelName");

        builder.Property(x => x.HostelCode)
            .HasMaxLength(Hostel.MaxHostelCodeLength)
            .IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.HostelCode })
            .IsUnique()
            .HasDatabaseName("UX_Hostels_TenantId_HostelCode");

        builder.Property(x => x.Address)
            .HasMaxLength(500);

        builder.Property(x => x.TimeZone)
            .HasMaxLength(Hostel.MaxTimeZoneLength)
            .IsRequired()
            .HasDefaultValue(Hostel.DefaultTimeZone);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);
    }
}