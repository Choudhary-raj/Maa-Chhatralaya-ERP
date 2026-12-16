using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Subscriptions;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class SubscriptionService : ISubscriptionService
{
    private const int DefaultTrialDurationDays = 30;
    private const string TrialPlanCode = "STARTER";

    private readonly IAuditLogService _auditLogService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SubscriptionService(
        IAuditLogService auditLogService,
        ICurrentUserService currentUserService,
        ISubscriptionRepository subscriptionRepository,
        IUnitOfWork unitOfWork)
    {
        _auditLogService = auditLogService;
        _currentUserService = currentUserService;
        _subscriptionRepository = subscriptionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task ExecuteCreateWithinQuotaAsync(
        long tenantId,
        SubscriptionQuota quota,
        Func<Task> createOperation,
        long? additionalTenantLockId = null)
    {
        string? rejection = null;

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var tenantIds = new[] { tenantId, additionalTenantLockId ?? tenantId }
                .Distinct().OrderBy(id => id);
            foreach (var id in tenantIds)
            {
                if (!await _subscriptionRepository.LockTenantAsync(id))
                {
                    rejection = "Tenant was not found.";
                    return;
                }
            }

            var subscription =
                await _subscriptionRepository.GetSubscriptionAsync(tenantId);

            if (subscription is null ||
                subscription.Status == SubscriptionStatuses.Unassigned)
            {
                await createOperation();
                return;
            }

            await ExpireTrialIfDueAsync(subscription);

            if (subscription.Status == SubscriptionStatuses.Trial)
            {
                if (subscription.TrialEndsAtUtc > DateTime.UtcNow)
                {
                    await createOperation();
                    return;
                }

                rejection =
                    "The tenant trial has expired. A SUPER_ADMIN must activate or assign a plan before creating this resource.";
                return;
            }

            if (subscription.Status != SubscriptionStatuses.Active)
            {
                rejection =
                    $"The tenant subscription is {subscription.Status}. A SUPER_ADMIN must reactivate or assign a plan before creating this resource.";
                return;
            }

            if (subscription.Plan is null)
            {
                rejection =
                    "The tenant subscription has no plan. Contact a SUPER_ADMIN before creating this resource.";
                return;
            }

            var usage = await _subscriptionRepository.GetUsageAsync(tenantId);
            var (current, limit, label) = GetQuotaValues(
                quota,
                usage,
                subscription.Plan);

            if (limit is not null && current >= limit.Value)
            {
                rejection =
                    $"The {label} limit for the {subscription.Plan.Name} plan has been reached ({current}/{limit.Value}). Upgrade the plan or reduce usage before creating more.";
                return;
            }

            await createOperation();
        });

        if (rejection is not null)
        {
            throw new BusinessRuleException(rejection);
        }
    }

    public async Task CreateInitialTrialAsync(
        long tenantId,
        long changedByUserId)
    {
        var existing = await _subscriptionRepository
            .GetSubscriptionAsync(tenantId);
        if (existing is not null)
        {
            throw new BusinessRuleException(
                "A subscription already exists for this tenant.");
        }

        var starterPlan = await _subscriptionRepository
            .GetPlanByCodeAsync(TrialPlanCode);
        if (starterPlan is null || !starterPlan.IsActive)
        {
            throw new InvalidOperationException(
                "The active Starter subscription plan is required to start a tenant trial.");
        }

        var nowUtc = DateTime.UtcNow;
        var subscription = new TenantSubscription
        {
            TenantId = tenantId,
            SubscriptionPlanId = starterPlan.SubscriptionPlanId,
            Plan = starterPlan,
            Status = SubscriptionStatuses.Trial,
            TrialStartedAtUtc = nowUtc,
            TrialDurationDays = DefaultTrialDurationDays,
            TrialEndsAtUtc = nowUtc.AddDays(DefaultTrialDurationDays),
            ChangedByUserId = changedByUserId > 0
                ? changedByUserId
                : null,
            ChangedAtUtc = nowUtc,
            PreviousStatus = SubscriptionStatuses.Unassigned,
            NewStatus = SubscriptionStatuses.Trial,
            PreviousPlanId = null,
            NewPlanId = starterPlan.SubscriptionPlanId,
            ChangeReason = "Automatic 30-day Starter trial.",
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };

        await _subscriptionRepository.AddSubscriptionAsync(subscription);

        if (changedByUserId > 0)
        {
            await LogSubscriptionActionAsync(
                changedByUserId,
                tenantId,
                "TrialStarted",
                "A 30-day Starter trial was automatically assigned.");
        }
    }

    public async Task<TenantSubscriptionResponse?> GetCurrentAsync(
        long tenantId)
    {
        var subscription = await GetAndExpireTrialAsync(tenantId);
        return subscription is null
            ? null
            : MapSubscription(subscription);
    }

    public async Task<SubscriptionLimitsResponse?> GetLimitsAsync(
        long tenantId)
    {
        var subscription = await GetAndExpireTrialAsync(tenantId);
        if (subscription is null)
        {
            return null;
        }

        var plan = subscription.Plan;
        return new SubscriptionLimitsResponse
        {
            TenantId = tenantId,
            Status = subscription.Status,
            PlanName = plan?.Name,
            QuotaEnforced = IsQuotaEnforced(subscription),
            MaxActiveUsers = plan?.MaxActiveUsers,
            MaxStudents = plan?.MaxStudents,
            MaxBranches = plan?.MaxBranches,
            MaxHostels = plan?.MaxHostels,
            MaxActiveBeds = plan?.MaxActiveBeds
        };
    }

    public async Task<SubscriptionUsageResponse?> GetUsageAsync(
        long tenantId)
    {
        var subscription = await GetAndExpireTrialAsync(tenantId);
        if (subscription is null)
        {
            return null;
        }

        var usage = await _subscriptionRepository.GetUsageAsync(tenantId);
        var plan = subscription.Plan;
        return new SubscriptionUsageResponse
        {
            TenantId = tenantId,
            Status = subscription.Status,
            PlanName = plan?.Name,
            QuotaEnforced = IsQuotaEnforced(subscription),
            ActiveUsers = usage.ActiveUsers,
            Students = usage.Students,
            Branches = usage.Branches,
            Hostels = usage.Hostels,
            ActiveBeds = usage.ActiveBeds,
            RemainingActiveUsers =
                Remaining(plan?.MaxActiveUsers, usage.ActiveUsers),
            RemainingStudents =
                Remaining(plan?.MaxStudents, usage.Students),
            RemainingBranches =
                Remaining(plan?.MaxBranches, usage.Branches),
            RemainingHostels =
                Remaining(plan?.MaxHostels, usage.Hostels),
            RemainingActiveBeds =
                Remaining(plan?.MaxActiveBeds, usage.ActiveBeds)
        };
    }

    public async Task<IReadOnlyList<SubscriptionPlanResponse>> GetPlansAsync()
    {
        var plans = await _subscriptionRepository.GetPlansAsync();
        return plans.Select(MapPlan).ToArray();
    }

    public async Task<SubscriptionPlanResponse> CreatePlanAsync(
        SubscriptionPlanRequest request)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        if (await _subscriptionRepository.GetPlanByCodeAsync(normalizedCode)
            is not null)
        {
            throw new BusinessRuleException(
                "A subscription plan with this code already exists.");
        }

        ValidatePlanRequest(request);
        var plan = new SubscriptionPlan();
        ApplyPlanRequest(plan, request, normalizedCode);
        plan.CreatedAtUtc = DateTime.UtcNow;

        await _subscriptionRepository.AddPlanAsync(plan);
        await _auditLogService.LogAsync(
            "Subscription",
            "PlanCreated",
            "SubscriptionPlan",
            plan.SubscriptionPlanId,
            $"Subscription plan '{plan.Code}' was created.");

        return MapPlan(plan);
    }

    public async Task<SubscriptionPlanResponse?> UpdatePlanAsync(
        long planId,
        SubscriptionPlanRequest request)
    {
        var plan = await _subscriptionRepository.GetPlanByIdAsync(planId);
        if (plan is null)
        {
            return null;
        }

        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        var existingCode = await _subscriptionRepository
            .GetPlanByCodeAsync(normalizedCode);
        if (existingCode is not null &&
            existingCode.SubscriptionPlanId != planId)
        {
            throw new BusinessRuleException(
                "A subscription plan with this code already exists.");
        }

        ValidatePlanRequest(request);
        ApplyPlanRequest(plan, request, normalizedCode);
        await _subscriptionRepository.SaveChangesAsync();

        await _auditLogService.LogAsync(
            "Subscription",
            "PlanUpdated",
            "SubscriptionPlan",
            plan.SubscriptionPlanId,
            $"Subscription plan '{plan.Code}' was updated.");

        return MapPlan(plan);
    }

    public async Task AssignPlanAsync(
        long tenantId,
        long planId,
        string reason)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (!await _subscriptionRepository.LockTenantAsync(tenantId))
            {
                throw new BusinessRuleException("Tenant was not found.");
            }

            var subscription = await _subscriptionRepository
                .GetSubscriptionAsync(tenantId);
            if (subscription is null)
            {
                throw new BusinessRuleException(
                    "Tenant subscription record was not found.");
            }

            var targetPlan = await _subscriptionRepository
                .GetPlanByIdAsync(planId);
            if (targetPlan is null || !targetPlan.IsActive)
            {
                throw new BusinessRuleException(
                    "The requested subscription plan is not active.");
            }

            var usage = await _subscriptionRepository.GetUsageAsync(tenantId);
            var exceededLimits = GetExceededLimits(usage, targetPlan);
            if (exceededLimits.Count > 0)
            {
                throw new BusinessRuleException(
                    $"Cannot assign the {targetPlan.Name} plan because current usage exceeds these limits: {string.Join("; ", exceededLimits)}.");
            }

            var actorId = GetActorId();
            var previousPlanId = subscription.SubscriptionPlanId;
            var previousStatus = subscription.Status;

            subscription.SubscriptionPlanId = targetPlan.SubscriptionPlanId;
            subscription.Plan = targetPlan;
            if (subscription.Status is SubscriptionStatuses.Unassigned or
                SubscriptionStatuses.Trial)
            {
                subscription.Status = SubscriptionStatuses.Active;
            }

            SetChangeAudit(
                subscription,
                actorId,
                previousStatus,
                subscription.Status,
                previousPlanId,
                targetPlan.SubscriptionPlanId,
                reason);

            await _subscriptionRepository.SaveChangesAsync();
            await LogSubscriptionActionAsync(
                actorId,
                tenantId,
                "PlanChanged",
                $"Plan changed from '{previousPlanId?.ToString() ?? "Unassigned"}' to '{targetPlan.Code}'. Reason: {reason}");
        });
    }

    public async Task SetTrialDurationAsync(
        long tenantId,
        int durationDays,
        string reason)
    {
        if (durationDays is < 1 or > 3650)
        {
            throw new BusinessRuleException(
                "Trial duration must be between 1 and 3650 days.");
        }

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var subscription = await GetLockedSubscriptionAsync(tenantId);
            if (subscription.Status != SubscriptionStatuses.Trial ||
                subscription.TrialStartedAtUtc is null)
            {
                throw new BusinessRuleException(
                    "Only a tenant with a trial subscription can have its trial duration changed.");
            }

            var actorId = GetActorId();
            var previousStatus = subscription.Status;
            var nowUtc = DateTime.UtcNow;

            subscription.TrialDurationDays = durationDays;
            subscription.TrialEndsAtUtc =
                subscription.TrialStartedAtUtc.Value.AddDays(durationDays);
            subscription.TrialExtendedByUserId = actorId;
            subscription.TrialExtendedAtUtc = nowUtc;
            subscription.TrialExtensionReason = reason.Trim();

            var newStatus = subscription.TrialEndsAtUtc <= nowUtc
                ? SubscriptionStatuses.Expired
                : SubscriptionStatuses.Trial;
            subscription.Status = newStatus;
            SetChangeAudit(
                subscription,
                actorId,
                previousStatus,
                newStatus,
                subscription.SubscriptionPlanId,
                subscription.SubscriptionPlanId,
                reason);

            await _subscriptionRepository.SaveChangesAsync();
            await LogSubscriptionActionAsync(
                actorId,
                tenantId,
                "TrialDurationChanged",
                $"Trial duration set to {durationDays} days. Reason: {reason}");

            if (newStatus != previousStatus)
            {
                await LogSubscriptionActionAsync(
                    actorId,
                    tenantId,
                    "SubscriptionStatusChanged",
                    $"Trial expired after the trial duration was changed. Reason: {reason}");
            }
        });
    }

    public async Task ConvertTrialToActiveAsync(
        long tenantId,
        string reason)
    {
        await SetStatusAsync(
            tenantId,
            SubscriptionStatuses.Active,
            reason,
            requireTrial: true);
    }

    public Task ChangeStatusAsync(
        long tenantId,
        string status,
        string reason)
    {
        if (status is not SubscriptionStatuses.Active and
            not SubscriptionStatuses.Suspended and
            not SubscriptionStatuses.Cancelled)
        {
            throw new BusinessRuleException(
                "Subscription status must be Active, Suspended, or Cancelled.");
        }

        return SetStatusAsync(
            tenantId,
            status,
            reason,
            requireTrial: false);
    }

    private async Task SetStatusAsync(
        long tenantId,
        string status,
        string reason,
        bool requireTrial)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var subscription = await GetLockedSubscriptionAsync(tenantId);
            if (requireTrial &&
                subscription.Status != SubscriptionStatuses.Trial)
            {
                throw new BusinessRuleException(
                    "Only a tenant with a trial subscription can be converted to Active.");
            }

            if (status == SubscriptionStatuses.Active &&
                subscription.SubscriptionPlanId is null)
            {
                throw new BusinessRuleException(
                    "Assign a subscription plan before activating this tenant.");
            }

            if (subscription.Status == status)
            {
                return;
            }

            var actorId = GetActorId();
            var previousStatus = subscription.Status;
            subscription.Status = status;
            SetChangeAudit(
                subscription,
                actorId,
                previousStatus,
                status,
                subscription.SubscriptionPlanId,
                subscription.SubscriptionPlanId,
                reason);

            await _subscriptionRepository.SaveChangesAsync();
            await LogSubscriptionActionAsync(
                actorId,
                tenantId,
                "SubscriptionStatusChanged",
                $"Subscription status changed from {previousStatus} to {status}. Reason: {reason}");
        });
    }

    private async Task<TenantSubscription> GetLockedSubscriptionAsync(
        long tenantId)
    {
        if (!await _subscriptionRepository.LockTenantAsync(tenantId))
        {
            throw new BusinessRuleException("Tenant was not found.");
        }

        return await _subscriptionRepository.GetSubscriptionAsync(tenantId)
            ?? throw new BusinessRuleException(
                "Tenant subscription record was not found.");
    }

    private async Task<TenantSubscription?> GetAndExpireTrialAsync(
        long tenantId)
    {
        TenantSubscription? subscription = null;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (!await _subscriptionRepository.LockTenantAsync(tenantId))
            {
                return;
            }

            subscription = await _subscriptionRepository
                .GetSubscriptionAsync(tenantId);
            if (subscription is not null)
            {
                await ExpireTrialIfDueAsync(subscription);
            }
        });

        return subscription;
    }

    private async Task ExpireTrialIfDueAsync(
        TenantSubscription subscription)
    {
        if (subscription.Status != SubscriptionStatuses.Trial ||
            subscription.TrialEndsAtUtc is null ||
            subscription.TrialEndsAtUtc > DateTime.UtcNow)
        {
            return;
        }

        var actorId = GetActorId();
        subscription.Status = SubscriptionStatuses.Expired;
        SetChangeAudit(
            subscription,
            actorId,
            SubscriptionStatuses.Trial,
            SubscriptionStatuses.Expired,
            subscription.SubscriptionPlanId,
            subscription.SubscriptionPlanId,
            "Trial period expired.");

        await _subscriptionRepository.SaveChangesAsync();
        await LogSubscriptionActionAsync(
            actorId,
            subscription.TenantId,
            "SubscriptionStatusChanged",
            "Trial subscription expired.");
    }

    private async Task LogSubscriptionActionAsync(
        long actorId,
        long tenantId,
        string action,
        string description)
    {
        await _auditLogService.LogForUserAsync(
            actorId,
            tenantId,
            "Subscription",
            action,
            "TenantSubscription",
            tenantId,
            description);
    }

    private long GetActorId()
    {
        var userId = _currentUserService.UserId;
        if (userId <= 0)
        {
            throw new BusinessRuleException(
                "A valid authenticated user is required for subscription changes.");
        }

        return userId;
    }

    private static void SetChangeAudit(
        TenantSubscription subscription,
        long actorId,
        string previousStatus,
        string newStatus,
        long? previousPlanId,
        long? newPlanId,
        string reason)
    {
        var nowUtc = DateTime.UtcNow;
        subscription.ChangedByUserId = actorId;
        subscription.ChangedAtUtc = nowUtc;
        subscription.PreviousStatus = previousStatus;
        subscription.NewStatus = newStatus;
        subscription.PreviousPlanId = previousPlanId;
        subscription.NewPlanId = newPlanId;
        subscription.ChangeReason = reason.Trim();
        subscription.UpdatedAtUtc = nowUtc;
    }

    private static (int Current, int? Limit, string Label) GetQuotaValues(
        SubscriptionQuota quota,
        SubscriptionUsage usage,
        SubscriptionPlan plan)
    {
        return quota switch
        {
            SubscriptionQuota.ActiveUsers =>
                (usage.ActiveUsers, plan.MaxActiveUsers, "active user"),
            SubscriptionQuota.Students =>
                (usage.Students, plan.MaxStudents, "student"),
            SubscriptionQuota.Branches =>
                (usage.Branches, plan.MaxBranches, "branch"),
            SubscriptionQuota.Hostels =>
                (usage.Hostels, plan.MaxHostels, "hostel"),
            SubscriptionQuota.ActiveBeds =>
                (usage.ActiveBeds, plan.MaxActiveBeds, "active bed"),
            _ => throw new ArgumentOutOfRangeException(nameof(quota))
        };
    }

    private static List<string> GetExceededLimits(
        SubscriptionUsage usage,
        SubscriptionPlan plan)
    {
        var exceeded = new List<string>();
        AddExceeded(exceeded, "Active Users", usage.ActiveUsers, plan.MaxActiveUsers);
        AddExceeded(exceeded, "Students", usage.Students, plan.MaxStudents);
        AddExceeded(exceeded, "Branches", usage.Branches, plan.MaxBranches);
        AddExceeded(exceeded, "Hostels", usage.Hostels, plan.MaxHostels);
        AddExceeded(exceeded, "Active Beds", usage.ActiveBeds, plan.MaxActiveBeds);
        return exceeded;
    }

    private static void AddExceeded(
        ICollection<string> exceeded,
        string label,
        int current,
        int? limit)
    {
        if (limit is not null && current > limit.Value)
        {
            exceeded.Add($"{label} {current}/{limit.Value}");
        }
    }

    private static int? Remaining(int? limit, int current) =>
        limit is null ? null : Math.Max(0, limit.Value - current);

    private static bool IsQuotaEnforced(TenantSubscription subscription) =>
        subscription.SubscriptionPlanId is not null &&
        subscription.Status == SubscriptionStatuses.Active;

    private static void ValidatePlanRequest(SubscriptionPlanRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Code) ||
            request.Code.Trim().Length > 40 ||
            string.IsNullOrWhiteSpace(request.Name) ||
            request.Name.Trim().Length > 100)
        {
            throw new BusinessRuleException(
                "Plan code and name are required and must fit their field limits.");
        }

        if (request.Currency.Trim().Length != 3 ||
            request.Currency.Any(character => !char.IsLetter(character)))
        {
            throw new BusinessRuleException(
                "Currency must be a three-letter ISO currency code.");
        }

        if (request.MonthlyPrice < 0 ||
            request.AnnualPrice < 0 ||
            request.MaxActiveUsers < 0 ||
            request.MaxStudents < 0 ||
            request.MaxBranches < 0 ||
            request.MaxHostels < 0 ||
            request.MaxActiveBeds < 0)
        {
            throw new BusinessRuleException(
                "Prices and quota limits cannot be negative.");
        }

        if (request.IsCustomPricing &&
            (request.MonthlyPrice is not null ||
             request.AnnualPrice is not null))
        {
            throw new BusinessRuleException(
                "Custom-priced plans must not specify fixed monthly or annual prices.");
        }

        if (request.Description.Length > 500)
        {
            throw new BusinessRuleException(
                "Plan description cannot exceed 500 characters.");
        }
    }

    private static void ApplyPlanRequest(
        SubscriptionPlan plan,
        SubscriptionPlanRequest request,
        string normalizedCode)
    {
        plan.Code = normalizedCode;
        plan.Name = request.Name.Trim();
        plan.Description = request.Description.Trim();
        plan.MonthlyPrice = request.MonthlyPrice;
        plan.AnnualPrice = request.AnnualPrice;
        plan.Currency = request.Currency.Trim().ToUpperInvariant();
        plan.MaxActiveUsers = request.MaxActiveUsers;
        plan.MaxStudents = request.MaxStudents;
        plan.MaxBranches = request.MaxBranches;
        plan.MaxHostels = request.MaxHostels;
        plan.MaxActiveBeds = request.MaxActiveBeds;
        plan.IsCustomPricing = request.IsCustomPricing;
        plan.IsActive = request.IsActive;
    }

    private static SubscriptionPlanResponse MapPlan(
        SubscriptionPlan plan) =>
        new()
        {
            SubscriptionPlanId = plan.SubscriptionPlanId,
            Code = plan.Code,
            Name = plan.Name,
            Description = plan.Description,
            MonthlyPrice = plan.MonthlyPrice,
            AnnualPrice = plan.AnnualPrice,
            Currency = plan.Currency,
            MaxActiveUsers = plan.MaxActiveUsers,
            MaxStudents = plan.MaxStudents,
            MaxBranches = plan.MaxBranches,
            MaxHostels = plan.MaxHostels,
            MaxActiveBeds = plan.MaxActiveBeds,
            IsCustomPricing = plan.IsCustomPricing,
            IsActive = plan.IsActive
        };

    private static TenantSubscriptionResponse MapSubscription(
        TenantSubscription subscription) =>
        new()
        {
            TenantId = subscription.TenantId,
            Status = subscription.Status,
            Plan = subscription.Plan is null
                ? null
                : MapPlan(subscription.Plan),
            TrialStartedAtUtc = subscription.TrialStartedAtUtc,
            TrialEndsAtUtc = subscription.TrialEndsAtUtc,
            TrialDurationDays = subscription.TrialDurationDays,
            TrialExtendedByUserId = subscription.TrialExtendedByUserId,
            TrialExtendedAtUtc = subscription.TrialExtendedAtUtc,
            TrialExtensionReason = subscription.TrialExtensionReason,
            ChangedByUserId = subscription.ChangedByUserId,
            ChangedAtUtc = subscription.ChangedAtUtc,
            PreviousStatus = subscription.PreviousStatus,
            NewStatus = subscription.NewStatus,
            PreviousPlanId = subscription.PreviousPlanId,
            NewPlanId = subscription.NewPlanId,
            ChangeReason = subscription.ChangeReason
        };
}
