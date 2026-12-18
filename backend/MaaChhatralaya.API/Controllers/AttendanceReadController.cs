using System.ComponentModel.DataAnnotations;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Attendance;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

/// <summary>
/// Attendance reads, authorized by the attendance.view permission rather than role names. They live beside
/// AttendanceController (same route prefix and routes) because that controller's class-level role gate would
/// otherwise still apply to these actions.
/// </summary>
[ApiController]
[Route("api/Attendance")]
[Authorize(Policy = PermissionCodes.ViewAttendance)]
public sealed class AttendanceReadController(IAttendanceService attendanceService) : ControllerBase
{
    private readonly IAttendanceService _attendanceService = attendanceService;

    [HttpGet("student/{studentId:long}")]
    public async Task<IActionResult> GetByStudent(
        long studentId,
        [FromQuery] long? branchId = null)
    {
        var records =
            await _attendanceService
                .GetByStudentIdAsync(
                    studentId,
                    branchId);

        return Ok(
            ApiResponse<IEnumerable<Attendance>>
                .SuccessResponse(
                    records,
                    "Attendance history retrieved successfully."));
    }

    [HttpGet("date/{date}")]
    public async Task<IActionResult> GetByDate(
        DateTimeOffset date,
        [FromQuery] long? branchId = null)
    {
        var records =
            await _attendanceService
                .GetByDateAsync(
                    ToCalendarDate(date),
                    branchId);

        return Ok(
            ApiResponse<IEnumerable<Attendance>>
                .SuccessResponse(
                    records,
                    "Attendance records retrieved successfully."));
    }

    [HttpGet("analytics/summary")]
    public async Task<IActionResult> GetAnalyticsSummary(
        [FromQuery] long? branchId = null)
    {
        // With a branchId the figures come from marked records of that branch only (stored BranchId).
        if (branchId is not null)
        {
            return Ok(
                ApiResponse<BranchAttendanceSummaryDto>
                    .SuccessResponse(
                        await _attendanceService.GetBranchSummaryAsync(branchId.Value),
                        "Branch attendance analytics retrieved successfully."));
        }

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
    public async Task<IActionResult> GetRangeAnalytics(
        [Required] DateTimeOffset? fromDate,
        [Required] DateTimeOffset? toDate,
        [FromQuery] long? branchId = null)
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

        if (branchId is not null)
        {
            return Ok(
                ApiResponse<BranchAttendanceRangeDto>
                    .SuccessResponse(
                        await _attendanceService.GetBranchRangeAsync(branchId.Value, from, to),
                        "Branch attendance range analytics retrieved successfully."));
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

    /// <summary>
    /// Active students of the branch not yet marked today (hostel-local date). Pending is not absent.
    /// </summary>
    [HttpGet("pending/branch/{branchId:long}")]
    public async Task<IActionResult> GetPending(long branchId)
    {
        return Ok(
            ApiResponse<PendingAttendanceDto>
                .SuccessResponse(
                    await _attendanceService.GetPendingAsync(branchId),
                    "Pending attendance retrieved successfully."));
    }

    /// <summary>
    /// Per-branch marked attendance of one hostel. Give both dates, or neither for today in the hostel's time zone.
    /// </summary>
    [HttpGet("analytics/hostel/{hostelId:long}")]
    public async Task<IActionResult> GetHostelBreakdown(
        long hostelId,
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate)
    {
        if (fromDate is null != toDate is null)
        {
            ModelState.AddModelError(
                nameof(fromDate),
                "fromDate and toDate must be given together.");

            return ValidationProblem(ModelState);
        }

        var from = fromDate is null ? (DateTime?)null : ToCalendarDate(fromDate.Value);
        var to = toDate is null ? (DateTime?)null : ToCalendarDate(toDate.Value);
        if (from > to)
        {
            ModelState.AddModelError(
                nameof(fromDate),
                "fromDate must not be after toDate.");

            return ValidationProblem(ModelState);
        }

        return Ok(
            ApiResponse<HostelAttendanceBreakdownDto>
                .SuccessResponse(
                    await _attendanceService.GetHostelBreakdownAsync(hostelId, from, to),
                    "Hostel attendance breakdown retrieved successfully."));
    }

    [HttpGet("analytics/monthly")]
    public async Task<IActionResult> GetMonthlyTrend(
        int? month,
        int? year,
        [FromQuery] long? branchId = null)
    {
        if (branchId is not null)
        {
            return Ok(
                ApiResponse<List<BranchAttendanceDailyDto>>
                    .SuccessResponse(
                        await _attendanceService.GetBranchMonthlyAsync(branchId.Value, month, year),
                        "Branch monthly attendance retrieved successfully."));
        }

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
