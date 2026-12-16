using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class BalanceTransferConfiguration : IEntityTypeConfiguration<BalanceTransfer>
{
    public void Configure(EntityTypeBuilder<BalanceTransfer> builder)
    {
        builder.ToTable("BalanceTransfers", table =>
        {
            table.HasCheckConstraint("CK_BalanceTransfers_TotalAmount", "\"TotalAmount\" > 0");
            table.HasCheckConstraint("CK_BalanceTransfers_Branches", "\"SourceBranchId\" <> \"DestinationBranchId\"");
        });
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.HasIndex(item => new { item.TenantId, item.IdempotencyKey }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.StudentId, item.Id });
        builder.Property(item => item.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.Property(item => item.SnapshotToken).HasMaxLength(64).IsRequired();
        builder.HasOne<Student>().WithMany().HasForeignKey(item => item.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>().WithMany()
            .HasForeignKey(item => new { item.TenantId, item.SourceBranchId })
            .HasPrincipalKey(item => new { item.TenantId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>().WithMany()
            .HasForeignKey(item => new { item.TenantId, item.DestinationBranchId })
            .HasPrincipalKey(item => new { item.TenantId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
