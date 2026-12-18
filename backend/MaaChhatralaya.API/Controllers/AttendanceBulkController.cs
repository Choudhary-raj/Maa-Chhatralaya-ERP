using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Attendance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

/// <summary>
/// Bulk attendance marking, authorized by the attendance.mark permission rather than role names. It lives
/// beside AttendanceController (same route prefix) because that controller's class-level role gate would
/// otherwise still apply to this action.
/// </summary>
[ApiController]
[Route("api/Attendance")]
public sealed class AttendanceBulkController(IAttendanceService attendanceService) : ControllerBase
{
    /// <summary>Marks explicitly selected students of one branch in one all-or-nothing batch.</summary>
    [HttpPost("mark/bulk")]
    [Authorize(Policy = PermissionCodes.MarkAttendance)]
    public async Task<IActionResult> MarkBulk(BulkMarkAttendanceRequest request)
    {
        return Ok(
            ApiResponse<BulkMarkAttendanceResultDto>
                .SuccessResponse(
                    await attendanceService.MarkBulkAsync(request),
                    "Bulk attendance marked successfully."));
    }
}
