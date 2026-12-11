using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class StudentFeeAssignmentConfiguration
    : IEntityTypeConfiguration<StudentFeeAssignment>
{
    public void Configure(
        EntityTypeBuilder<StudentFeeAssignment> builder)
    {
        builder.ToTable(
            "StudentFeeAssignments");

        builder.HasKey(
            x => x.Id);

        builder.Property(
            x => x.AssignedAmount)
            .HasPrecision(18, 2);

        builder.Property(
            x => x.IsActive)
            .HasDefaultValue(true);
    }
}