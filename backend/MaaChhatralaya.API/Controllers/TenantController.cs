using Microsoft.AspNetCore.Mvc;
using MaaChhatralaya.Application.Contracts;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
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
}