using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class RecoveryCaseConfiguration
    : IEntityTypeConfiguration<RecoveryCase>
{
    public void Configure(
        EntityTypeBuilder<RecoveryCase> builder)
    {
        builder.ToTable("RecoveryCases");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.PendingAmount)
            .HasPrecision(18, 2);

        builder.Property(x => x.Status)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Notes)
            .HasMaxLength(1000);
    }
}