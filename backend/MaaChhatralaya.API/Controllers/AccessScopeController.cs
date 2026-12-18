using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.AccessScopes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

/// <summary>
/// Manages who is mapped to which Hostel or Branch. The service repeats the owner check against the
/// database. Scopes are recorded only: no endpoint reads them to allow or deny access.
/// </summary>
[ApiController]
[Route("api/AccessScopes")]
[Authorize(Roles = "SUPER_ADMIN,ADMIN")]
public sealed class AccessScopeController(IAccessScopeService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] long? userId, [FromQuery] bool includeRevoked = false) =>
        Ok(ApiResponse<List<AccessScopeResponse>>.SuccessResponse(
            await service.ListAsync(userId, includeRevoked),
            "Access scopes retrieved successfully."));

    [HttpGet("readiness")]
    public async Task<IActionResult> GetReadiness() =>
        Ok(ApiResponse<AccessScopeReadiness>.SuccessResponse(
            await service.GetReadinessAsync(),
            "Access scope readiness retrieved successfully."));

    [HttpPost]
    public async Task<IActionResult> Assign(AssignAccessScopeRequest request) =>
        Ok(ApiResponse<AccessScopeResponse>.SuccessResponse(
            await service.AssignAsync(request),
            "Access scope assigned successfully."));

    [HttpPost("{scopeId:long}/revoke")]
    public async Task<IActionResult> Revoke(long scopeId) =>
        Ok(ApiResponse<AccessScopeResponse>.SuccessResponse(
            await service.RevokeAsync(scopeId),
            "Access scope revoked successfully."));
}
