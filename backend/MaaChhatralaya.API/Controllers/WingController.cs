using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Wings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

/// <summary>
/// Optional wings of a branch. Permission-first: every action requires its own
/// structure.* permission policy (no role gates). The tenant always comes from the
/// authenticated user through IWingService; it is never read from the request.
/// Missing or other-tenant entities -> 404, rule violations -> 409 (ExceptionMiddleware).
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class WingController : ControllerBase
{
    private readonly IWingService _wingService;

    public WingController(IWingService wingService)
    {
        _wingService = wingService;
    }

    [Authorize(Policy = PermissionCodes.CreateWing)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateWingRequest request)
    {
        var wing = await _wingService.CreateAsync(
            request.BranchId,
            request.WingName,
            request.WingCode);

        return Ok(
            ApiResponse<WingResponse>.SuccessResponse(
                WingResponse.From(wing),
                "Wing created successfully."));
    }

    [Authorize(Policy = PermissionCodes.ViewStructure)]
    [HttpGet("branch/{branchId:long}")]
    public async Task<IActionResult> GetByBranch(
        long branchId,
        [FromQuery] bool includeInactive = false)
    {
        var wings = await _wingService.ListByBranchAsync(branchId, includeInactive);

        return Ok(
            ApiResponse<IEnumerable<WingResponse>>.SuccessResponse(
                wings.Select(WingResponse.From).ToList(),
                "Wings retrieved successfully."));
    }

    [Authorize(Policy = PermissionCodes.ViewStructure)]
    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var wing = await _wingService.GetByIdAsync(id);
        if (wing is null)
        {
            return WingNotFound();
        }

        return Ok(
            ApiResponse<WingResponse>.SuccessResponse(
                WingResponse.From(wing),
                "Wing retrieved successfully."));
    }

    [Authorize(Policy = PermissionCodes.UpdateWing)]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, UpdateWingRequest request)
    {
        var wing = await _wingService.UpdateAsync(id, request.WingName, request.WingCode);

        return Ok(
            ApiResponse<WingResponse>.SuccessResponse(
                WingResponse.From(wing),
                "Wing updated successfully."));
    }

    /// <summary>Idempotent: 200 with the current state whether or not it changed.</summary>
    [Authorize(Policy = PermissionCodes.DeactivateWing)]
    [HttpPatch("{id:long}/deactivate")]
    public async Task<IActionResult> Deactivate(long id)
    {
        await _wingService.DeactivateAsync(id);

        return await CurrentStateAsync(id, isActive: false, "Wing deactivated successfully.");
    }

    /// <summary>Idempotent: 200 with the current state whether or not it changed.</summary>
    [Authorize(Policy = PermissionCodes.ReactivateWing)]
    [HttpPatch("{id:long}/reactivate")]
    public async Task<IActionResult> Reactivate(long id)
    {
        await _wingService.ReactivateAsync(id);

        return await CurrentStateAsync(id, isActive: true, "Wing reactivated successfully.");
    }

    /// <summary>
    /// The current state after an idempotent PATCH. A completed deactivate/reactivate
    /// guarantees the activity state, so it is set from the operation: the repository's
    /// GetByIdAsync is a tracked read and the state change is a bulk ExecuteUpdate, so a
    /// re-read in the same request returns the tracked (pre-change) instance.
    /// </summary>
    private async Task<IActionResult> CurrentStateAsync(long id, bool isActive, string message)
    {
        var wing = await _wingService.GetByIdAsync(id);
        if (wing is null)
        {
            return WingNotFound();
        }

        // Set on the response only; the tracked entity is never modified.
        var response = WingResponse.From(wing);
        response.IsActive = isActive;

        return Ok(
            ApiResponse<WingResponse>.SuccessResponse(
                response,
                message));
    }

    private NotFoundObjectResult WingNotFound() =>
        NotFound(ApiResponse<object>.FailureResponse("Wing not found."));
}
