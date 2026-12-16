using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Branches;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN,ACCOUNTANT")]
public class BranchController : ControllerBase
{
    private readonly IBranchService _branchService;

    public BranchController(IBranchService branchService)
    {
        _branchService = branchService;
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN")]
    [HttpPost]
    public async Task<IActionResult> Create(CreateBranchRequest request)
    {
        var branch = new Branch
        {
            HostelId = request.HostelId,
            BranchCode = request.BranchCode,
            BranchName = request.BranchName
        };

        await _branchService.CreateAsync(branch);

        return Ok(
            ApiResponse<bool>.SuccessResponse(
                true,
                "Branch created successfully."));
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN")]
    [HttpPatch("{id:long}/deactivate")]
    public async Task<IActionResult> Deactivate(long id)
    {
        await _branchService.DeactivateAsync(id);

        return Ok(
            ApiResponse<bool>.SuccessResponse(
                true,
                "Branch deactivated successfully."));
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN")]
    [HttpPatch("{id:long}/reactivate")]
    public async Task<IActionResult> Reactivate(long id)
    {
        await _branchService.ReactivateAsync(id);

        return Ok(
            ApiResponse<bool>.SuccessResponse(
                true,
                "Branch reactivated successfully."));
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var branches = await _branchService.GetAllAsync();
        var response = branches.Select(branch => new BranchResponse
        {
            BranchId = branch.BranchId,
            TenantId = branch.TenantId,
            HostelId = branch.HostelId,
            BranchCode = branch.BranchCode,
            BranchName = branch.BranchName,
            IsActive = branch.IsActive,
            IsMainBranch = branch.IsMainBranch
        });

        return Ok(
            ApiResponse<IEnumerable<BranchResponse>>.SuccessResponse(
                response,
                "Branches retrieved successfully."));
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var branch = await _branchService.GetByIdAsync(id);
        if (branch is null)
        {
            return NotFound(
                ApiResponse<object>.FailureResponse(
                    "Branch not found."));
        }

        var response = new BranchResponse
        {
            BranchId = branch.BranchId,
            TenantId = branch.TenantId,
            HostelId = branch.HostelId,
            BranchCode = branch.BranchCode,
            BranchName = branch.BranchName,
            IsActive = branch.IsActive,
            IsMainBranch = branch.IsMainBranch
        };

        return Ok(
            ApiResponse<BranchResponse>.SuccessResponse(
                response,
                "Branch retrieved successfully."));
    }
}
