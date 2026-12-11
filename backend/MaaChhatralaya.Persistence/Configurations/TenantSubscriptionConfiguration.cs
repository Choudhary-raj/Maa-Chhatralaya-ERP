using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class TenantSubscriptionConfiguration
    : IEntityTypeConfiguration<TenantSubscription>
{
    public void Configure(EntityTypeBuilder<TenantSubscription> builder)
    {
        builder.ToTable("tenant_subscriptions");

        builder.HasKey(subscription => subscription.TenantId);

        builder.Property(subscription => subscription.Status)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(subscription => subscription.PreviousStatus)
            .HasMaxLength(20);

        builder.Property(subscription => subscription.NewStatus)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(subscription => subscription.TrialExtensionReason)
            .HasMaxLength(500);

        builder.Property(subscription => subscription.ChangeReason)
            .HasMaxLength(500);

        builder.HasOne<Tenant>()
            .WithOne()
            .HasForeignKey<TenantSubscription>(
                subscription => subscription.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(subscription => subscription.Plan)
            .WithMany()
            .HasForeignKey(subscription => subscription.SubscriptionPlanId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(subscription => subscription.Status);
    }
}
