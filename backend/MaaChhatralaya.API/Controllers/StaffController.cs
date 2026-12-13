using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Staff;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Authorize]
[Route("api/staff")]
public sealed class StaffController : ControllerBase
{
    private readonly IStaffService _staffService;

    public StaffController(IStaffService staffService)
    {
        _staffService = staffService;
    }

    [HttpPost]
    [Authorize(Roles = "SUPER_ADMIN,ADMIN")]
    public async Task<IActionResult> Create(CreateStaffRequest request)
    {
        var staff = new Staff
        {
            FullName = request.FullName
        };

        await _staffService.CreateAsync(staff);

        var response = new CreateStaffResponse
        {
            StaffId = staff.Id,
            EmployeeCode = staff.EmployeeCode,
            FullName = staff.FullName,
            TenantId = staff.TenantId
        };

        return Ok(ApiResponse<CreateStaffResponse>.SuccessResponse(
            response,
            "Staff created successfully."));
    }

    [HttpGet]
    [Authorize(Roles = "SUPER_ADMIN,ADMIN")]
    public async Task<IActionResult> GetAll()
    {
        var staff = await _staffService.GetAllAsync();
        var response = staff.Select(record => new CreateStaffResponse
        {
            StaffId = record.Id,
            EmployeeCode = record.EmployeeCode,
            FullName = record.FullName,
            TenantId = record.TenantId
        });

        return Ok(ApiResponse<IEnumerable<CreateStaffResponse>>.SuccessResponse(
            response,
            "Staff retrieved successfully."));
    }
}
