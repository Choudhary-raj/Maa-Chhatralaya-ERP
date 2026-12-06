using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public class BedAllocationConfiguration
    : IEntityTypeConfiguration<BedAllocation>
{
    public void Configure(EntityTypeBuilder<BedAllocation> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.AllocationDate)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Bed)
            .WithMany()
            .HasForeignKey(x => x.BedId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
