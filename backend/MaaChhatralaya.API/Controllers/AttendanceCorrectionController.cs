using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Attendance;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

// Kept apart from AttendanceController, whose class-level role gate would also apply here.
[ApiController]
[Route("api/Attendance/{attendanceId:long}/corrections")]
[Authorize]
public sealed class AttendanceCorrectionController(IAttendanceCorrectionService service) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = PermissionCodes.CorrectAttendance)]
    public async Task<IActionResult> Correct(long attendanceId, CorrectAttendanceRequest request)
    {
        var attendance = await service.CorrectAsync(attendanceId, request);
        if (attendance is null)
        {
            ModelState.AddModelError(string.Empty, "The correction does not change the record.");
            return ValidationProblem(ModelState);
        }

        return Ok(ApiResponse<Attendance>.SuccessResponse(attendance, "Attendance corrected successfully."));
    }

    [HttpGet]
    [Authorize(Policy = PermissionCodes.ViewAttendanceCorrections)]
    public async Task<IActionResult> GetHistory(long attendanceId) =>
        Ok(ApiResponse<List<AttendanceCorrection>>.SuccessResponse(
            await service.GetHistoryAsync(attendanceId),
            "Attendance correction history retrieved successfully."));
}
