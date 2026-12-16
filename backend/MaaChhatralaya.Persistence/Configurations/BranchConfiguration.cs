using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Persistence.Configurations;

public class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("branches", table =>
            table.HasCheckConstraint(
                "CK_branches_MainBranchRequiresHostel",
                "\"IsMainBranch\" = FALSE OR \"HostelId\" IS NOT NULL"));

        builder.HasKey(x => x.BranchId);

        builder.HasAlternateKey(x => new { x.TenantId, x.BranchId });

        builder.Property(x => x.BranchCode)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.BranchName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.IsMainBranch)
            .HasDefaultValue(false);

        builder.HasOne<Hostel>()
            .WithMany()
            .HasForeignKey(x => new { x.TenantId, x.HostelId })
            .HasPrincipalKey(hostel => new { hostel.TenantId, hostel.HostelId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.HostelId });
        builder.HasIndex(x => new { x.TenantId, x.HostelId })
            .IsUnique()
            .HasFilter("\"IsMainBranch\" = TRUE")
            .HasDatabaseName("UX_branches_TenantId_HostelId_MainBranch");
    }
}