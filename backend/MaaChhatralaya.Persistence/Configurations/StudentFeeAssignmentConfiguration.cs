using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class StudentFeeAssignmentConfiguration
    : IEntityTypeConfiguration<StudentFeeAssignment>
{
    public void Configure(
        EntityTypeBuilder<StudentFeeAssignment> builder)
    {
        builder.ToTable("StudentFeeAssignments", table =>
        {
            table.HasCheckConstraint(
                "CK_StudentFeeAssignments_PayableStatus", "\"PayableStatus\" BETWEEN 0 AND 4");
            table.HasCheckConstraint(
                "CK_StudentFeeAssignments_AssignedAmount", "\"AssignedAmount\" >= 0");
        });

        builder.HasKey(
            x => x.Id);

        builder.HasAlternateKey(x => new { x.TenantId, x.Id });

        builder.Property(
            x => x.AssignedAmount)
            .HasPrecision(18, 2);

        builder.Property(
            x => x.IsActive)
            .HasDefaultValue(true);

        builder.Property(x => x.PayableStatus)
            .HasDefaultValue(FeeAssignmentPayableStatus.Payable)
            .HasSentinel((FeeAssignmentPayableStatus)(-1));
    }
}