using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Persistence.Configurations;

public class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("branches");

        builder.HasKey(x => x.BranchId);

        builder.HasAlternateKey(x => new { x.TenantId, x.BranchId });

        builder.Property(x => x.BranchCode)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.BranchName)
            .HasMaxLength(200)
            .IsRequired();
    }
}