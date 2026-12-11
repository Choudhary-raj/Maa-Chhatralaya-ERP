using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Complaints;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN")]
public class ComplaintController : ControllerBase
{
    private readonly IComplaintService _complaintService;

    public ComplaintController(
        IComplaintService complaintService)
    {
        _complaintService = complaintService;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        CreateComplaintRequest request)
    {
        var complaint = new Complaint
        {
            StudentId = request.StudentId,
            Title = request.Title,
            Description = request.Description,
            Category = request.Category
        };

        await _complaintService.CreateAsync(
            complaint);

        return Ok(
            ApiResponse<bool>
                .SuccessResponse(
                    true,
                    "Complaint created successfully."));
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var complaints =
            await _complaintService.GetAllAsync();

        return Ok(
            ApiResponse<IEnumerable<Complaint>>
                .SuccessResponse(
                    complaints,
                    "Complaints retrieved successfully."));
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(
        long id)
    {
        var complaint =
            await _complaintService.GetByIdAsync(id);

        if (complaint is null)
        {
            return NotFound(
                ApiResponse<object>
                    .FailureResponse(
                        "Complaint not found."));
        }

        return Ok(
            ApiResponse<Complaint>
                .SuccessResponse(
                    complaint,
                    "Complaint retrieved successfully."));
    }

    [HttpGet("student/{studentId:long}")]
    public async Task<IActionResult> GetByStudent(
        long studentId)
    {
        var complaints =
            await _complaintService
                .GetByStudentIdAsync(
                    studentId);

        return Ok(
            ApiResponse<IEnumerable<Complaint>>
                .SuccessResponse(
                    complaints,
                    "Student complaints retrieved successfully."));
    }

    [HttpPatch("{id:long}/resolve")]
    public async Task<IActionResult> Resolve(
        long id)
    {
        await _complaintService
            .ResolveAsync(id);

        return Ok(
            ApiResponse<bool>
                .SuccessResponse(
                    true,
                    "Complaint resolved successfully."));
    }
}