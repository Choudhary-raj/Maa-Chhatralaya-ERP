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

        // Database backstop for the allocation rules: at most one active allocation per bed and per
        // student. Released rows (IsActive = false) are history and are never constrained.
        builder.HasIndex(x => x.BedId, ActiveBedIndex)
            .IsUnique()
            .HasFilter("\"IsActive\" = TRUE");

        builder.HasIndex(x => x.StudentId, ActiveStudentIndex)
            .IsUnique()
            .HasFilter("\"IsActive\" = TRUE");
    }

    public const string ActiveBedIndex = "UX_BedAllocations_Bed_Active";
    public const string ActiveStudentIndex = "UX_BedAllocations_Student_Active";
}