using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public class BedAllocationConfiguration
    : IEntityTypeConfiguration<BedAllocation>
{
    public void Configure(
        EntityTypeBuilder<BedAllocation> builder)
    {
        builder.HasKey(
            x => x.AllocationId);

        builder.Property(
            x => x.AllocatedDate)
            .IsRequired();

        builder.Property(
            x => x.IsActive)
            .HasDefaultValue(true);
    }
}