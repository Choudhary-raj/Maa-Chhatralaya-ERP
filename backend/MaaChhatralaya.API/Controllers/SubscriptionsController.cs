using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Subscriptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Authorize]
[Route("api/subscriptions")]
public sealed class SubscriptionsController : ControllerBase
{
    private readonly ICurrentUserService _currentUserService;
    private readonly ISubscriptionService _subscriptionService;

    public SubscriptionsController(
        ICurrentUserService currentUserService,
        ISubscriptionService subscriptionService)
    {
        _currentUserService = currentUserService;
        _subscriptionService = subscriptionService;
    }

    [Authorize(Roles = "ADMIN,SUPER_ADMIN")]
    [HttpGet("current")]
    public async Task<ActionResult<TenantSubscriptionResponse>> GetCurrent()
    {
        var subscription = await _subscriptionService.GetCurrentAsync(
            _currentUserService.TenantId);
        return subscription is null ? NotFound() : Ok(subscription);
    }

    [Authorize(Roles = "ADMIN,SUPER_ADMIN")]
    [HttpGet("limits")]
    public async Task<ActionResult<SubscriptionLimitsResponse>> GetLimits()
    {
        var limits = await _subscriptionService.GetLimitsAsync(
            _currentUserService.TenantId);
        return limits is null ? NotFound() : Ok(limits);
    }

    [Authorize(Roles = "ADMIN,SUPER_ADMIN")]
    [HttpGet("usage")]
    public async Task<ActionResult<SubscriptionUsageResponse>> GetUsage()
    {
        var usage = await _subscriptionService.GetUsageAsync(
            _currentUserService.TenantId);
        return usage is null ? NotFound() : Ok(usage);
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpGet("plans")]
    public async Task<ActionResult<IReadOnlyList<SubscriptionPlanResponse>>>
        GetPlans()
    {
        return Ok(await _subscriptionService.GetPlansAsync());
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpPost("plans")]
    public async Task<ActionResult<SubscriptionPlanResponse>> CreatePlan(
        SubscriptionPlanRequest request)
    {
        var plan = await _subscriptionService.CreatePlanAsync(request);
        return CreatedAtAction(nameof(GetPlans), new { id = plan.SubscriptionPlanId }, plan);
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpPut("plans/{planId:long}")]
    public async Task<ActionResult<SubscriptionPlanResponse>> UpdatePlan(
        long planId,
        SubscriptionPlanRequest request)
    {
        var plan = await _subscriptionService.UpdatePlanAsync(planId, request);
        return plan is null ? NotFound() : Ok(plan);
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpGet("tenants/{tenantId:long}")]
    public async Task<ActionResult<TenantSubscriptionResponse>>
        GetTenantSubscription(long tenantId)
    {
        var subscription =
            await _subscriptionService.GetCurrentAsync(tenantId);
        return subscription is null ? NotFound() : Ok(subscription);
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpGet("tenants/{tenantId:long}/limits")]
    public async Task<ActionResult<SubscriptionLimitsResponse>>
        GetTenantLimits(long tenantId)
    {
        var limits = await _subscriptionService.GetLimitsAsync(tenantId);
        return limits is null ? NotFound() : Ok(limits);
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpGet("tenants/{tenantId:long}/usage")]
    public async Task<ActionResult<SubscriptionUsageResponse>>
        GetTenantUsage(long tenantId)
    {
        var usage = await _subscriptionService.GetUsageAsync(tenantId);
        return usage is null ? NotFound() : Ok(usage);
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpPost("tenants/{tenantId:long}/plan")]
    public async Task<IActionResult> AssignPlan(
        long tenantId,
        AssignSubscriptionPlanRequest request)
    {
        await _subscriptionService.AssignPlanAsync(
            tenantId,
            request.PlanId,
            request.Reason);
        return NoContent();
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpPut("tenants/{tenantId:long}/trial-duration")]
    public async Task<IActionResult> SetTrialDuration(
        long tenantId,
        TrialDurationRequest request)
    {
        await _subscriptionService.SetTrialDurationAsync(
            tenantId,
            request.DurationDays,
            request.Reason);
        return NoContent();
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpPost("tenants/{tenantId:long}/trial/convert")]
    public async Task<IActionResult> ConvertTrial(
        long tenantId,
        SubscriptionActionRequest request)
    {
        await _subscriptionService.ConvertTrialToActiveAsync(
            tenantId,
            request.Reason);
        return NoContent();
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpPost("tenants/{tenantId:long}/activate")]
    public async Task<IActionResult> Activate(
        long tenantId,
        SubscriptionActionRequest request)
    {
        await _subscriptionService.ChangeStatusAsync(
            tenantId,
            SubscriptionStatuses.Active,
            request.Reason);
        return NoContent();
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpPost("tenants/{tenantId:long}/suspend")]
    public async Task<IActionResult> Suspend(
        long tenantId,
        SubscriptionActionRequest request)
    {
        await _subscriptionService.ChangeStatusAsync(
            tenantId,
            SubscriptionStatuses.Suspended,
            request.Reason);
        return NoContent();
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpPost("tenants/{tenantId:long}/cancel")]
    public async Task<IActionResult> Cancel(
        long tenantId,
        SubscriptionActionRequest request)
    {
        await _subscriptionService.ChangeStatusAsync(
            tenantId,
            SubscriptionStatuses.Cancelled,
            request.Reason);
        return NoContent();
    }
}
