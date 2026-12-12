using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Students;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class StudentController : ControllerBase
{
    private readonly IStudentService _studentService;

    public StudentController(
        IStudentService studentService)
    {
        _studentService = studentService;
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

}