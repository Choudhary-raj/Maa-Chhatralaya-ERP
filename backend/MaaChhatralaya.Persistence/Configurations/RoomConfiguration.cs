using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.HasOne<Floor>()
            .WithMany()
            .HasForeignKey(x => new { x.TenantId, x.BranchId, x.FloorId })
            .HasPrincipalKey(floor => new { floor.TenantId, floor.BranchId, floor.FloorId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FloorId });
    }
}
