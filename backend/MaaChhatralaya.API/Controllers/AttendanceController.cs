using System.ComponentModel.DataAnnotations;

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
        DateTimeOffset date)
    {
        var records =
            await _attendanceService
                .GetByDateAsync(
                    ToCalendarDate(date));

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
        [Required] DateTimeOffset? fromDate,
        [Required] DateTimeOffset? toDate)
{
    var from = ToCalendarDate(fromDate!.Value);
    var to = ToCalendarDate(toDate!.Value);

    if (from > to)
    {
        ModelState.AddModelError(
            nameof(fromDate),
            "fromDate must not be after toDate.");

        return ValidationProblem(ModelState);
    }

    var analytics =
        await _attendanceService
            .GetRangeAnalyticsAsync(
                from,
                to);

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
    var result =
        await _attendanceService
            .GetMonthlyTrendAsync(
                month,
                year);

    return Ok(
        ApiResponse<List<AttendanceDailyTrendDto>>
            .SuccessResponse(
                result,
                "Monthly attendance trend retrieved successfully."));
}

// Attendance dates are calendar dates stored as midnight UTC. Keep the date exactly as
// the caller wrote it: converting the instant to UTC first could move it to another day.
private static DateTime ToCalendarDate(DateTimeOffset value) =>
    DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);

}