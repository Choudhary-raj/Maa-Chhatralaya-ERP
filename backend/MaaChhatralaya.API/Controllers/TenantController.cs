using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Subscriptions;
using MaaChhatralaya.Application.DTOs.Tenants;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN")]
public class TenantController : ControllerBase
{
    private readonly ITenantService _tenantService;
    private readonly IPrimaryAdminService _primaryAdminService;

    public TenantController(ITenantService tenantService, IPrimaryAdminService primaryAdminService)
    {
        _tenantService = tenantService;
        _primaryAdminService = primaryAdminService;
    }

    [HttpGet("{tenantId:long}/primary-admin")]
    public async Task<IActionResult> GetPrimaryAdmin(long tenantId) =>
        Ok(await _primaryAdminService.GetAsync(tenantId));

    [HttpGet("{tenantId:long}/primary-admin/history")]
    public async Task<IActionResult> GetPrimaryAdminHistory(long tenantId) =>
        Ok(await _primaryAdminService.GetHistoryAsync(tenantId));

    [HttpPut("{tenantId:long}/primary-admin")]
    public async Task<IActionResult> SetPrimaryAdmin(long tenantId, SetPrimaryAdminRequest request) =>
        Ok(await _primaryAdminService.SetAsync(tenantId, request));

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var tenants = await _tenantService.GetAllAsync();

        return Ok(tenants);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        CreateTenantRequest request)
    {
        var tenant = new MaaChhatralaya.Domain.Entities.Tenant
        {
            TenantCode = request.TenantCode,
            OrganizationName = request.OrganizationName,
            BusinessMode = request.BusinessMode,
            FlatModeEnabled = request.FlatModeEnabled
        };

        await _tenantService.CreateAsync(tenant);

        return StatusCode(
            StatusCodes.Status201Created,
            new
            {
                tenant.TenantId,
                tenant.TenantCode,
                tenant.OrganizationName,
                SubscriptionStatus = "Trial",
                TrialDurationDays = 30
            });
    }
}