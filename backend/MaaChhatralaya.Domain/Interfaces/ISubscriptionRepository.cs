using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface ISubscriptionRepository
{
    Task<bool> LockTenantAsync(long tenantId);

    Task<TenantSubscription?> GetSubscriptionAsync(long tenantId);

    Task<SubscriptionPlan?> GetPlanByIdAsync(long planId);

    Task<SubscriptionPlan?> GetPlanByCodeAsync(string code);

    Task<IReadOnlyList<SubscriptionPlan>> GetPlansAsync();

    Task<SubscriptionUsage> GetUsageAsync(long tenantId);

    Task AddSubscriptionAsync(TenantSubscription subscription);

    Task AddPlanAsync(SubscriptionPlan plan);

    Task SaveChangesAsync();
}
