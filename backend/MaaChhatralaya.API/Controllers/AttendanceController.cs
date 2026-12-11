using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Attendance;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN")]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;

    public AttendanceController(
        IAttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    [HttpPost("mark")]
    public async Task<IActionResult> MarkAttendance(
        MarkAttendanceRequest request)
    {
        var attendance = new Attendance
        {
            StudentId = request.StudentId,
            IsPresent = request.IsPresent,
            Remarks = request.Remarks
        };

        await _attendanceService
            .MarkAttendanceAsync(
                attendance);

        return Ok(
            ApiResponse<bool>
                .SuccessResponse(
                    true,
                    "Attendance marked successfully."));
    }

    [HttpGet("student/{studentId:long}")]
    public async Task<IActionResult> GetByStudent(
        long studentId)
    {
        var records =
            await _attendanceService
                .GetByStudentIdAsync(
                    studentId);

        return Ok(
            ApiResponse<IEnumerable<Attendance>>
                .SuccessResponse(
                    records,
                    "Attendance history retrieved successfully."));
    }

    [HttpGet("date/{date}")]
    public async Task<IActionResult> GetByDate(
        DateTime date)
    {
        var records =
            await _attendanceService
                .GetByDateAsync(
                    date);

        return Ok(
            ApiResponse<IEnumerable<Attendance>>
                .SuccessResponse(
                    records,
                    "Attendance records retrieved successfully."));
    }

[HttpGet("analytics/summary")]
public async Task<IActionResult>
    GetAnalyticsSummary()
{
    var analytics =
        await _attendanceService
            .GetAnalyticsSummaryAsync();

    return Ok(
        ApiResponse<AttendanceAnalyticsDto>
            .SuccessResponse(
                analytics,
                "Attendance analytics retrieved successfully."));
}

[HttpGet("analytics/range")]
public async Task<IActionResult>
    GetRangeAnalytics(
        DateTime fromDate,
        DateTime toDate)
{
    var analytics =
        await _attendanceService
            .GetRangeAnalyticsAsync(
                fromDate,
                toDate);

    return Ok(
        ApiResponse<AttendanceRangeAnalyticsDto>
            .SuccessResponse(
                analytics,
                "Attendance range analytics retrieved successfully."));
}

[HttpGet("analytics/monthly")]
public async Task<IActionResult>
    GetMonthlyTrend(
        int? month,
        int? year)
{
    month ??=
        DateTime.UtcNow.Month;

    year ??=
        DateTime.UtcNow.Year;

    var result =
        await _attendanceService
            .GetMonthlyTrendAsync(
                month.Value,
                year.Value);

    return Ok(
        ApiResponse<List<AttendanceDailyTrendDto>>
            .SuccessResponse(
                result,
                "Monthly attendance trend retrieved successfully."));
}

}