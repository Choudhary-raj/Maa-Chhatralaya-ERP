using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Attendance;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

/// <summary>
/// Single attendance marking, still role-gated. Attendance reads are in AttendanceReadController
/// (attendance.view), bulk marking is in AttendanceBulkController (attendance.mark), both on the same routes.
/// </summary>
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
}
