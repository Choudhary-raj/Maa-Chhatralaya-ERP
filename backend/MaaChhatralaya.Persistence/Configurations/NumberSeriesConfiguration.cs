using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class NumberSeriesConfiguration : IEntityTypeConfiguration<NumberSeries>
{
    public void Configure(EntityTypeBuilder<NumberSeries> builder)
    {
        builder.ToTable("number_series", table =>
        {
            table.HasCheckConstraint("CK_number_series_prefix", "\"Prefix\" ~ '^[A-Z0-9]+(-[A-Z0-9]+)*$'");
            table.HasCheckConstraint("CK_number_series_last_number", "\"LastNumber\" >= 0");
            table.HasCheckConstraint("CK_number_series_identifier_type", "\"IdentifierType\" BETWEEN 1 AND 6");
            table.HasCheckConstraint("CK_number_series_configuration_version", "\"ConfigurationVersion\" > 0");
        });
        builder.HasKey(series => series.NumberSeriesId);
        builder.Property(series => series.Prefix).HasMaxLength(20).IsRequired();
        builder.Property(series => series.ConfigurationVersion).HasDefaultValue(1L);
        builder.HasIndex(series => new { series.TenantId, series.IdentifierType }).IsUnique();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(series => series.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
