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

        return Ok(
            ApiResponse<bool>
                .SuccessResponse(
                    true,
                    "Student admitted successfully."));
    }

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
}