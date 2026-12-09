using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Auth;
using MaaChhatralaya.Application.DTOs.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Authorize]
[Route("api/security")]
public sealed class SecurityController : ControllerBase
{
    private readonly ISecuritySettingsService _securitySettingsService;

    public SecurityController(
        ISecuritySettingsService securitySettingsService)
    {
        _securitySettingsService = securitySettingsService;
    }

    [HttpGet("profile")]
    public async Task<ActionResult<SecurityProfileResponse>> GetProfile()
    {
        var profile = await _securitySettingsService.GetProfileAsync();
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request)
    {
        var changed = await _securitySettingsService.ChangePasswordAsync(
            request.CurrentPassword,
            request.NewPassword);

        return changed ? NoContent() : Unauthorized();
    }

    [HttpGet("sessions")]
    public async Task<ActionResult<IReadOnlyList<UserSessionResponse>>>
        GetSessions()
    {
        return Ok(
            await _securitySettingsService.GetActiveSessionsAsync());
    }

    [HttpDelete("sessions/{id:long}")]
    public async Task<IActionResult> RevokeSession(long id)
    {
        var revoked = await _securitySettingsService.RevokeSessionAsync(id);
        return revoked ? NoContent() : NotFound();
    }

    [HttpPost("revoke-all-sessions")]
    public async Task<IActionResult> RevokeAllSessions()
    {
        var revoked = await _securitySettingsService
            .RevokeAllOtherSessionsAsync();

        return revoked ? NoContent() : Unauthorized();
    }
}
