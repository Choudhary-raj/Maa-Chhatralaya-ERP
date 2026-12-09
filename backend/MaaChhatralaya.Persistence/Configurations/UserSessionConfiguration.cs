using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class UserSessionConfiguration
    : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions");

        builder.HasKey(session => session.UserSessionId);

        builder.Property(session => session.DeviceName)
            .HasMaxLength(200);

        builder.Property(session => session.IpAddress)
            .HasMaxLength(45);

        builder.Property(session => session.UserAgent)
            .HasMaxLength(512);

        builder.Property(session => session.CreatedAtUtc)
            .IsRequired();

        builder.Property(session => session.LastSeenAtUtc)
            .IsRequired();

        builder.HasIndex(session => session.RefreshTokenId)
            .IsUnique();

        builder.HasIndex(session => new
        {
            session.UserId,
            session.TenantId,
            session.RevokedAtUtc
        });

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(session => session.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(session => session.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<RefreshToken>()
            .WithMany()
            .HasForeignKey(session => session.RefreshTokenId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
