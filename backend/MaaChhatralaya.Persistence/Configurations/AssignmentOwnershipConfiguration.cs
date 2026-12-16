using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class AssignmentOwnershipConfiguration : IEntityTypeConfiguration<AssignmentOwnership>
{
    public void Configure(EntityTypeBuilder<AssignmentOwnership> builder)
    {
        builder.ToTable("AssignmentOwnerships");
        builder.HasKey(item => item.Id);
        builder.HasIndex(item => new { item.TenantId, item.StudentFeeAssignmentId }).IsUnique();

        builder.HasOne<StudentFeeAssignment>()
            .WithMany()
            .HasForeignKey(item => new { item.TenantId, item.StudentFeeAssignmentId })
            .HasPrincipalKey(item => new { item.TenantId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(item => new { item.TenantId, item.BranchId })
            .HasPrincipalKey(item => new { item.TenantId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
