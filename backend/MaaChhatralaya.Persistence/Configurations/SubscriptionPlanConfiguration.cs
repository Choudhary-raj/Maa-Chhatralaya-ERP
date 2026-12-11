using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class SubscriptionPlanConfiguration
    : IEntityTypeConfiguration<SubscriptionPlan>
{
    private static readonly DateTime SeededAtUtc =
        new(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<SubscriptionPlan> builder)
    {
        builder.ToTable("subscription_plans");

        builder.HasKey(plan => plan.SubscriptionPlanId);

        builder.Property(plan => plan.Code)
            .HasMaxLength(40)
            .IsRequired();

        builder.HasIndex(plan => plan.Code)
            .IsUnique();

        builder.Property(plan => plan.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(plan => plan.Description)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(plan => plan.MonthlyPrice)
            .HasPrecision(12, 2);

        builder.Property(plan => plan.AnnualPrice)
            .HasPrecision(12, 2);

        builder.Property(plan => plan.Currency)
            .HasMaxLength(3)
            .IsRequired();

        builder.HasData(
            new SubscriptionPlan
            {
                SubscriptionPlanId = 1,
                Code = "STARTER",
                Name = "Starter",
                Description = "Starter subscription plan.",
                MonthlyPrice = 999m,
                AnnualPrice = null,
                Currency = "INR",
                MaxStudents = 100,
                MaxActiveUsers = 5,
                MaxBranches = 1,
                MaxHostels = 1,
                MaxActiveBeds = 100,
                IsActive = true,
                CreatedAtUtc = SeededAtUtc
            },
            new SubscriptionPlan
            {
                SubscriptionPlanId = 2,
                Code = "PROFESSIONAL",
                Name = "Professional",
                Description = "Professional subscription plan.",
                MonthlyPrice = 2999m,
                AnnualPrice = null,
                Currency = "INR",
                MaxStudents = 500,
                MaxActiveUsers = 20,
                MaxBranches = 3,
                MaxHostels = 3,
                MaxActiveBeds = 500,
                IsActive = true,
                CreatedAtUtc = SeededAtUtc
            },
            new SubscriptionPlan
            {
                SubscriptionPlanId = 3,
                Code = "ENTERPRISE",
                Name = "Enterprise",
                Description = "Custom enterprise subscription plan.",
                MonthlyPrice = null,
                AnnualPrice = null,
                Currency = "INR",
                MaxStudents = null,
                MaxActiveUsers = null,
                MaxBranches = null,
                MaxHostels = null,
                MaxActiveBeds = null,
                IsCustomPricing = true,
                IsActive = true,
                CreatedAtUtc = SeededAtUtc
            });
    }
}
