using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Students;
using MaaChhatralaya.Application.Services;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class StudentController : ControllerBase
{
    private readonly IStudentService _studentService;
    private readonly IStudentTransferService _transferService;
    private readonly IBedAllocationService _allocationService;

    public StudentController(
        IStudentService studentService,
        IStudentTransferService transferService,
        IBedAllocationService allocationService)
    {
        _studentService = studentService;
        _transferService = transferService;
        _allocationService = allocationService;
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN")]
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateStudentRequest request)
    {
        var student = new Student
        {
            BranchId = request.BranchId,
            RoomId = request.RoomId,
            BedId = request.BedId,
            FullName = request.FullName,
            MobileNumber = request.MobileNumber,
            Email = request.Email,
            Address = request.Address
        };

        await _studentService.CreateAsync(student);

        return Ok(new StudentCreateResponse
        {
            Success = true,
            Data = true,
            Message = "Student admitted successfully.",
            StudentCode = student.StudentCode
        });
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN")]
    [HttpPost("/api/students/{id:long}/transfer")]
    [EndpointSummary("Transfer a student to another bed")]
    [EndpointDescription("Transfers the authenticated tenant's student atomically and returns the old and new placement. StudentCode remains unchanged.")]
    [ProducesResponseType(typeof(ApiResponse<StudentTransferResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Transfer(
        [Range(typeof(long), "1", "9223372036854775807")] long id,
        StudentTransferRequest request)
    {
        var response = await _transferService.TransferAsync(id, request.DestinationBedId);
        return Ok(ApiResponse<StudentTransferResponse>.SuccessResponse(
            response, "Student transferred successfully."));
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN")]
    [HttpGet("/api/students/{id:long}/allocation-history")]
    [EndpointSummary("View a student's allocation history")]
    [EndpointDescription("Returns active and released allocations in chronological order within the authenticated tenant. Location details use current references and are null when unavailable.")]
    [ProducesResponseType(typeof(ApiResponse<StudentAllocationHistoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AllocationHistory(
        [Range(typeof(long), "1", "9223372036854775807")] long id)
    {
        var response = await _allocationService.GetHistoryAsync(id);
        return Ok(ApiResponse<StudentAllocationHistoryResponse>.SuccessResponse(
            response, "Student allocation history retrieved successfully."));
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN,ACCOUNTANT,WARDEN")]
    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(
        long id)
    {
        var student =
            await _studentService.GetByIdAsync(id);

        if (student is null)
        {
            return NotFound(
                ApiResponse<object>
                    .FailureResponse(
                        "Student not found."));
        }

        return Ok(
            ApiResponse<Student>
                .SuccessResponse(
                    student,
                    "Student retrieved successfully."));
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN,ACCOUNTANT,WARDEN")]
    [HttpGet("by-code/{studentCode}")]
    [EndpointSummary("Find a student by StudentCode")]
    [EndpointDescription("Matches the entire StudentCode case-insensitively within the authenticated tenant. Foreign and missing codes return the same 404 response.")]
    [ProducesResponseType(typeof(ApiResponse<Student>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetByCode(string studentCode)
    {
        var student = await _studentService.GetByCodeAsync(studentCode);

        if (student is null)
        {
            return NotFound(ApiResponse<object>.FailureResponse("Student not found."));
        }

        return Ok(ApiResponse<Student>.SuccessResponse(
            student, "Student retrieved successfully."));
    }

    [Authorize(Policy = PermissionCodes.ViewStudents)]
    [HttpGet("list")]
    [EndpointSummary("List the tenant's students, one page at a time")]
    [EndpointDescription("Authorized by the student.view permission. Tenant-wide: branchId only narrows the list, it is NOT an access restriction, because Hostel/Branch scoped access is not enforced yet. Search matches part of the full name or student code (case-insensitive). Results are ordered by StudentCode then StudentId. Contact data (mobile, email, address) is never returned.")]
    [ProducesResponseType(typeof(ApiResponse<StudentListResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromServices] IStudentListService studentListService,
        [Range(1, StudentListService.MaxPage)] int page = 1,
        [Range(1, StudentListService.MaxPageSize)] int pageSize = 25,
        [StringLength(StudentListService.MaxSearchLength)] string? search = null,
        [Range(typeof(long), "1", "9223372036854775807")] long? branchId = null,
        bool? isActive = null)
    {
        var response = await studentListService.GetPageAsync(
            search, branchId, isActive, page, pageSize);

        return Ok(ApiResponse<StudentListResponse>.SuccessResponse(
            response, "Students retrieved successfully."));
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN,ACCOUNTANT,WARDEN")]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var students =
            await _studentService.GetAllAsync();

        return Ok(
            ApiResponse<IEnumerable<Student>>
                .SuccessResponse(
                    students,
                    "Students retrieved successfully."));
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN")]
    [HttpPut("{id:long}")]
public async Task<IActionResult> Update(
    long id,
    UpdateStudentRequest request)
{
    var student =
        await _studentService
            .GetByIdAsync(id);

    if (student is null)
    {
        return NotFound(
            ApiResponse<object>
                .FailureResponse(
                    "Student not found."));
    }

    student.FullName =
        request.FullName;

    student.MobileNumber =
        request.MobileNumber;

    student.Email =
        request.Email;

    student.Address =
        request.Address;

    await _studentService
        .UpdateAsync(student);

    return Ok(
        ApiResponse<bool>
            .SuccessResponse(
                true,
                "Student updated successfully."));
}

[Authorize(Roles = "SUPER_ADMIN,ADMIN")]
[HttpPatch("{id:long}/deactivate")]
public async Task<IActionResult> Deactivate(
    long id)
{
    var student =
        await _studentService
            .GetByIdAsync(id);

    if (student is null)
    {
        return NotFound(
            ApiResponse<object>
                .FailureResponse(
                    "Student not found."));
    }

    await _studentService
        .DeactivateAsync(student);

    return Ok(
        ApiResponse<bool>
            .SuccessResponse(
                true,
                "Student deactivated successfully."));
}

[Authorize(Roles = "SUPER_ADMIN,ADMIN")]
[HttpPatch("{id:long}/reactivate")]
public async Task<IActionResult> Reactivate(long id)
{
    await _studentService.ReactivateAsync(id);

    return Ok(
        ApiResponse<bool>.SuccessResponse(
            true,
            "Student reactivated successfully."));
}

}