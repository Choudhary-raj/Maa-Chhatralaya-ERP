using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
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
            FullName = request.FullName,
            BranchId = request.BranchId
        };

        var response = await _staffService.CreateAsync(staff);

        return Ok(ApiResponse<CreateStaffResponse>.SuccessResponse(
            response,
            "Staff created successfully."));
    }

    [HttpGet]
    [Authorize(Policy = PermissionCodes.ViewStaff)]
    public async Task<IActionResult> GetAll([FromQuery] long? branchId, [FromQuery] bool? isActive)
    {
        var response = await _staffService.GetAllAsync(branchId, isActive);

        return Ok(ApiResponse<IEnumerable<CreateStaffResponse>>.SuccessResponse(
            response,
            "Staff retrieved successfully."));
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = "SUPER_ADMIN,ADMIN")]
    public async Task<IActionResult> Update(long id, UpdateStaffRequest request)
    {
        var response = await _staffService.UpdateAsync(id, request);
        return Ok(ApiResponse<CreateStaffResponse>.SuccessResponse(
            response,
            "Staff updated successfully."));
    }

    [HttpPatch("{id:long}/deactivate")]
    [Authorize(Roles = "SUPER_ADMIN,ADMIN")]
    public async Task<IActionResult> Deactivate(long id)
    {
        await _staffService.DeactivateAsync(id);
        return Ok(ApiResponse<bool>.SuccessResponse(true, "Staff deactivated successfully."));
    }
}
