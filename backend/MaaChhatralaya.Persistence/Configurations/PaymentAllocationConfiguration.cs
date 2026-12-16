using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class PaymentAllocationConfiguration : IEntityTypeConfiguration<PaymentAllocation>
{
    public void Configure(EntityTypeBuilder<PaymentAllocation> builder)
    {
        builder.ToTable("PaymentAllocations", table =>
            table.HasCheckConstraint("CK_PaymentAllocations_AllocatedAmount", "\"AllocatedAmount\" > 0"));
        builder.HasKey(item => item.Id);
        builder.HasOne<FeeTransaction>()
            .WithMany()
            .HasForeignKey(item => item.FeeTransactionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentFeeAssignment>()
            .WithMany()
            .HasForeignKey(item => item.StudentFeeAssignmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.TenantId, item.FeeTransactionId, item.StudentFeeAssignmentId })
            .IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.StudentFeeAssignmentId });
    }
}
