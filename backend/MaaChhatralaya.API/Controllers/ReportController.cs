using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Common;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportController(
        IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("students")]
    [Authorize(Roles = "SUPER_ADMIN")]
    public async Task<IActionResult>
        GetStudents()
    {
        var result =
            await _reportService
                .GetStudentReportAsync();

        return Ok(result);
    }

    [HttpGet("occupancy")]
    [Authorize(Roles = "SUPER_ADMIN")]
public async Task<IActionResult>
    GetOccupancy()
{
    var result =
        await _reportService
            .GetOccupancyReportAsync();

    return Ok(result);
}

[HttpGet("fees")]
[Authorize(Policy = PermissionCodes.ReadFinancialReports)]
public async Task<IActionResult>
    GetFees()
{
    var result =
        await _reportService
            .GetFeeCollectionReportAsync();

    return Ok(result);
}

[HttpGet("complaints")]
[Authorize(Roles = "SUPER_ADMIN")]
public async Task<IActionResult>
    GetComplaints()
{
    var result =
        await _reportService
            .GetComplaintSummaryReportAsync();

    return Ok(result);
}

[HttpGet("attendance")]
[Authorize(Roles = "SUPER_ADMIN")]
public async Task<IActionResult>
    GetAttendance()
{
    var result =
        await _reportService
            .GetAttendanceReportAsync();

    return Ok(result);
}

[HttpGet("defaulters")]
[Authorize(Policy = PermissionCodes.ReadFinancialReports)]
public async Task<IActionResult>
    GetDefaulters()
{
    var result =
        await _reportService
            .GetFeeDefaultersReportAsync();

    return Ok(result);
}

[HttpGet("branch-outstanding")]
[Authorize(Policy = PermissionCodes.ReadFinancialReports)]
public async Task<IActionResult> GetBranchOutstanding()
{
    return Ok(await _reportService.GetBranchOutstandingAsync());
}

}
