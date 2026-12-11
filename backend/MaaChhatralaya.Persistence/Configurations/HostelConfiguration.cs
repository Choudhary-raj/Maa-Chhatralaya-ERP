using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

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

        builder.Property(x => x.HostelName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.HostelCode)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Address)
            .HasMaxLength(500);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);
    }
}