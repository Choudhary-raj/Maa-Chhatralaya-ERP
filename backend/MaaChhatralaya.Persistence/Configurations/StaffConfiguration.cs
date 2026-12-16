using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class StaffConfiguration : IEntityTypeConfiguration<Staff>
{
    public void Configure(EntityTypeBuilder<Staff> builder)
    {
        builder.ToTable("staff");
        builder.HasKey(staff => staff.Id);
        builder.Property(staff => staff.EmployeeCode)
            .HasMaxLength(44)
            .IsRequired();
        builder.Property(staff => staff.FullName)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(staff => staff.IsActive)
            .HasDefaultValue(true)
            .HasSentinel(true);
        builder.Property(staff => staff.CreatedAt)
            .IsRequired();
        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(staff => staff.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(staff => new { staff.TenantId, staff.EmployeeCode })
            .IsUnique();
        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(staff => new { staff.TenantId, staff.BranchId })
            .HasPrincipalKey(branch => new { branch.TenantId, branch.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(staff => new { staff.TenantId, staff.BranchId });
    }
}
