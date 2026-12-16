using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Floors;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

/// <summary>
/// Optional floors of a branch, directly or inside a wing of the same branch.
/// Permission-first: every action requires its own structure.* permission policy
/// (no role gates). The tenant always comes from the authenticated user through
/// IFloorService; it is never read from the request. Missing or other-tenant
/// entities -> 404, rule violations -> 409 (ExceptionMiddleware).
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FloorController : ControllerBase
{
    private readonly IFloorService _floorService;

    public FloorController(IFloorService floorService)
    {
        _floorService = floorService;
    }

    [Authorize(Policy = PermissionCodes.CreateFloor)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateFloorRequest request)
    {
        var floor = await _floorService.CreateAsync(
            request.BranchId,
            request.WingId,
            request.FloorNumber!.Value,
            request.FloorName);

        return Ok(
            ApiResponse<FloorResponse>.SuccessResponse(
                FloorResponse.From(floor),
                "Floor created successfully."));
    }

    /// <summary>
    /// Floors of a branch. No filter: every floor of the branch (with or without a
    /// wing). <paramref name="wingId"/>: floors of that wing (404 when the wing is not
    /// in the branch). <paramref name="withoutWing"/>: floors placed directly under
    /// the branch. The two filters are mutually exclusive.
    /// </summary>
    [Authorize(Policy = PermissionCodes.ViewStructure)]
    [HttpGet("branch/{branchId:long}")]
    public async Task<IActionResult> GetByBranch(
        long branchId,
        [FromQuery] long? wingId = null,
        [FromQuery] bool withoutWing = false,
        [FromQuery] bool includeInactive = false)
    {
        if (wingId.HasValue && withoutWing)
        {
            return BadRequest(
                ApiResponse<object>.FailureResponse(
                    "Use either wingId or withoutWing, not both."));
        }

        List<Floor> floors = wingId.HasValue || withoutWing
            ? await _floorService.ListByWingAsync(branchId, wingId, includeInactive)
            : await _floorService.ListByBranchAsync(branchId, includeInactive);

        return Ok(
            ApiResponse<IEnumerable<FloorResponse>>.SuccessResponse(
                floors.Select(FloorResponse.From).ToList(),
                "Floors retrieved successfully."));
    }

    [Authorize(Policy = PermissionCodes.ViewStructure)]
    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var floor = await _floorService.GetByIdAsync(id);
        if (floor is null)
        {
            return FloorNotFound();
        }

        return Ok(
            ApiResponse<FloorResponse>.SuccessResponse(
                FloorResponse.From(floor),
                "Floor retrieved successfully."));
    }

    [Authorize(Policy = PermissionCodes.UpdateFloor)]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, UpdateFloorRequest request)
    {
        var floor = await _floorService.UpdateAsync(
            id,
            request.FloorNumber!.Value,
            request.FloorName);

        return Ok(
            ApiResponse<FloorResponse>.SuccessResponse(
                FloorResponse.From(floor),
                "Floor updated successfully."));
    }

    /// <summary>Idempotent: 200 with the current state whether or not it changed.</summary>
    [Authorize(Policy = PermissionCodes.DeactivateFloor)]
    [HttpPatch("{id:long}/deactivate")]
    public async Task<IActionResult> Deactivate(long id)
    {
        await _floorService.DeactivateAsync(id);

        return await CurrentStateAsync(id, isActive: false, "Floor deactivated successfully.");
    }

    /// <summary>Idempotent: 200 with the current state whether or not it changed.</summary>
    [Authorize(Policy = PermissionCodes.ReactivateFloor)]
    [HttpPatch("{id:long}/reactivate")]
    public async Task<IActionResult> Reactivate(long id)
    {
        await _floorService.ReactivateAsync(id);

        return await CurrentStateAsync(id, isActive: true, "Floor reactivated successfully.");
    }

    /// <summary>
    /// The current state after an idempotent PATCH. A completed deactivate/reactivate
    /// guarantees the activity state, so it is set from the operation: the repository's
    /// GetByIdAsync is a tracked read and the state change is a bulk ExecuteUpdate, so a
    /// re-read in the same request returns the tracked (pre-change) instance.
    /// </summary>
    private async Task<IActionResult> CurrentStateAsync(long id, bool isActive, string message)
    {
        var floor = await _floorService.GetByIdAsync(id);
        if (floor is null)
        {
            return FloorNotFound();
        }

        // Set on the response only; the tracked entity is never modified.
        var response = FloorResponse.From(floor);
        response.IsActive = isActive;

        return Ok(
            ApiResponse<FloorResponse>.SuccessResponse(
                response,
                message));
    }

    private NotFoundObjectResult FloorNotFound() =>
        NotFound(ApiResponse<object>.FailureResponse("Floor not found."));
}
