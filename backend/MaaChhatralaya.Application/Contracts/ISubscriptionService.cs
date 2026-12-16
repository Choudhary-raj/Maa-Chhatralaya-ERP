using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.Subscriptions;

namespace MaaChhatralaya.Application.Contracts;

public interface ISubscriptionService
{
    Task ExecuteCreateWithinQuotaAsync(
        long tenantId,
        SubscriptionQuota quota,
        Func<Task> createOperation,
        long? additionalTenantLockId = null);

    Task CreateInitialTrialAsync(
        long tenantId,
        long changedByUserId);

    Task<TenantSubscriptionResponse?> GetCurrentAsync(long tenantId);

    Task<SubscriptionLimitsResponse?> GetLimitsAsync(long tenantId);

    Task<SubscriptionUsageResponse?> GetUsageAsync(long tenantId);

    Task<IReadOnlyList<SubscriptionPlanResponse>> GetPlansAsync();

    Task<SubscriptionPlanResponse> CreatePlanAsync(
        SubscriptionPlanRequest request);

    Task<SubscriptionPlanResponse?> UpdatePlanAsync(
        long planId,
        SubscriptionPlanRequest request);

    Task AssignPlanAsync(
        long tenantId,
        long planId,
        string reason);

    Task SetTrialDurationAsync(
        long tenantId,
        int durationDays,
        string reason);

    Task ConvertTrialToActiveAsync(
        long tenantId,
        string reason);

    Task ChangeStatusAsync(
        long tenantId,
        string status,
        string reason);
}
