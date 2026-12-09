using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Subscriptions;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN")]
public class TenantController : ControllerBase
{
    private readonly ITenantService _tenantService;

    public TenantController(ITenantService tenantService)
    {
        _tenantService = tenantService;
    }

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