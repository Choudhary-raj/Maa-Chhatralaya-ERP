using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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

        return Ok("Student Admitted Successfully");
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(
        long id)
    {
        var student =
            await _studentService.GetByIdAsync(id);

        if (student is null)
        {
            return NotFound();
        }

        return Ok(student);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var students =
            await _studentService.GetAllAsync();

        return Ok(students);
    }
}