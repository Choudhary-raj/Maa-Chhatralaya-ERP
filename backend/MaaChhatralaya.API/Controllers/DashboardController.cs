using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Dashboard;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _service;

    public DashboardController(
        IDashboardService service)
    {
        _service = service;
    }

    [HttpGet("summary")]
    public async Task<IActionResult>
        GetSummary()
    {
        var data =
            await _service
                .GetSummaryAsync();

        return Ok(
            ApiResponse<DashboardSummaryDto>
                .SuccessResponse(
                    data,
                    "Dashboard summary retrieved successfully."));
    }
[HttpGet("outstanding-fees")]
public async Task<IActionResult>
    GetOutstandingFees()
{
    var data =
        await _service
            .GetOutstandingFeeDashboardAsync();

    return Ok(data);
}


    
}