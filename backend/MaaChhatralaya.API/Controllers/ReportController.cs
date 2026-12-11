using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.Application.Contracts;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN")]
public class ReportController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportController(
        IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("students")]
    public async Task<IActionResult>
        GetStudents()
    {
        var result =
            await _reportService
                .GetStudentReportAsync();

        return Ok(result);
    }

    [HttpGet("occupancy")]
public async Task<IActionResult>
    GetOccupancy()
{
    var result =
        await _reportService
            .GetOccupancyReportAsync();

    return Ok(result);
}

[HttpGet("fees")]
public async Task<IActionResult>
    GetFees()
{
    var result =
        await _reportService
            .GetFeeCollectionReportAsync();

    return Ok(result);
}

[HttpGet("complaints")]
public async Task<IActionResult>
    GetComplaints()
{
    var result =
        await _reportService
            .GetComplaintSummaryReportAsync();

    return Ok(result);
}

[HttpGet("attendance")]
public async Task<IActionResult>
    GetAttendance()
{
    var result =
        await _reportService
            .GetAttendanceReportAsync();

    return Ok(result);
}

[HttpGet("defaulters")]
public async Task<IActionResult>
    GetDefaulters()
{
    var result =
        await _reportService
            .GetFeeDefaultersReportAsync();

    return Ok(result);
}

}
