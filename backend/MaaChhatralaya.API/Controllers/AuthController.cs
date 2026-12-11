using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Auth;
using MaaChhatralaya.Application.DTOs.Users;
using MaaChhatralaya.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPasswordResetService _passwordResetService;
    private readonly ISecuritySettingsService _securitySettingsService;

    public AuthController(
        IUserService userService,
        IJwtTokenService jwtTokenService,
        IRefreshTokenService refreshTokenService,
        ICurrentUserService currentUserService,
        IPasswordResetService passwordResetService,
        ISecuritySettingsService securitySettingsService)
    {
        _userService = userService;
        _jwtTokenService = jwtTokenService;
        _refreshTokenService = refreshTokenService;
        _currentUserService = currentUserService;
        _passwordResetService = passwordResetService;
        _securitySettingsService = securitySettingsService;
    }

    [HttpPost("login")]
    [EnableRateLimiting("LoginRateLimit")]
    public async Task<IActionResult> Login(
        LoginRequest request)
    {
        var user = await _userService
            .LoginAsync(
                request.Username,
                request.Password);

        if (user is null)
        {
            return Unauthorized();
        }

        var userAgent = Request.Headers["User-Agent"].ToString();
        var session = await _refreshTokenService.IssueAsync(
            user,
            Truncate(
                string.IsNullOrWhiteSpace(userAgent)
                    ? "Unknown device"
                    : userAgent,
                200),
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Truncate(userAgent, 512));

        if (session is null)
        {
            return Unauthorized();
        }

        string token;
        try
        {
            token = _jwtTokenService.GenerateToken(
                user,
                session.UserSessionId);
        }
        catch (InvalidOperationException)
        {
            await _refreshTokenService.RevokeAsync(session.RefreshToken);
            throw;
        }

        return Ok(new LoginResponse
        {
            Token = token,
            RefreshToken = session.RefreshToken,
            UserId = user.UserId,
            TenantId = user.TenantId,
            RoleId = user.RoleId,
            Username = user.Username
        });
    }

    [HttpPost("refresh")]
    [EnableRateLimiting("RefreshRateLimit")]
    public async Task<IActionResult> Refresh(
        RefreshTokenRequest request)
    {
        var result = await _refreshTokenService.RefreshAsync(
            request.RefreshToken);

        return result is null
            ? Unauthorized()
            : Ok(result);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        RefreshTokenRequest request)
    {
        var revoked = await _refreshTokenService.RevokeAsync(
            request.RefreshToken);

        return revoked
            ? NoContent()
            : Unauthorized();
    }

    [Authorize]
    [HttpPost("logout-all")]
    public async Task<IActionResult> LogoutAll()
    {
        var userId = _currentUserService.UserId;
        var tenantId = _currentUserService.TenantId;

        if (userId <= 0 || tenantId <= 0)
        {
            return Unauthorized();
        }

        var revoked = await _securitySettingsService
            .RevokeAllSessionsAsync();

        return revoked ? NoContent() : Unauthorized();
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting("PasswordResetRateLimit")]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordRequest request)
    {
        await _passwordResetService.RequestPasswordResetAsync(
            request.UsernameOrEmail);

        return Ok(new AuthMessageResponse
        {
            Message =
                "If the account exists, password reset instructions have been generated."
        });
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("PasswordResetRateLimit")]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordRequest request)
    {
        var reset = await _passwordResetService.ResetPasswordAsync(
            request.Token,
            request.NewPassword);

        return reset
            ? Ok(new AuthMessageResponse
            {
                Message = "Password reset successful."
            })
            : Unauthorized(new AuthMessageResponse
            {
                Message = "Unable to reset password."
            });
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request)
    {
        var userId = _currentUserService.UserId;
        var tenantId = _currentUserService.TenantId;
        if (userId <= 0 || tenantId <= 0)
        {
            return Unauthorized();
        }

        var changed = await _securitySettingsService.ChangePasswordAsync(
            request.CurrentPassword,
            request.NewPassword);

        return changed
            ? NoContent()
            : Unauthorized();
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength
            ? value
            : value[..maxLength];
    }
}