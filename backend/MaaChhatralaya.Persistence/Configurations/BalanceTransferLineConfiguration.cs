using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class BalanceTransferLineConfiguration : IEntityTypeConfiguration<BalanceTransferLine>
{
    public void Configure(EntityTypeBuilder<BalanceTransferLine> builder)
    {
        builder.ToTable("BalanceTransferLines", table =>
            table.HasCheckConstraint("CK_BalanceTransferLines_Amount", "\"Amount\" > 0"));
        builder.HasKey(item => item.Id);
        builder.HasIndex(item => new { item.TenantId, item.BalanceTransferId, item.StudentFeeAssignmentId })
            .IsUnique();
        builder.HasOne<BalanceTransfer>().WithMany()
            .HasForeignKey(item => new { item.TenantId, item.BalanceTransferId })
            .HasPrincipalKey(item => new { item.TenantId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentFeeAssignment>().WithMany()
            .HasForeignKey(item => new { item.TenantId, item.StudentFeeAssignmentId })
            .HasPrincipalKey(item => new { item.TenantId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
