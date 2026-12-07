using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Auth;
using MaaChhatralaya.Application.DTOs.Users;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthController(
        IUserService userService,
        IJwtTokenService jwtTokenService)
    {
        _userService = userService;
        _jwtTokenService = jwtTokenService;
    }

    [HttpPost("login")]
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

        var token = _jwtTokenService
            .GenerateToken(user);

        return Ok(new LoginResponse
        {
            Token = token,
            UserId = user.UserId,
            TenantId = user.TenantId,
            RoleId = user.RoleId,
            Username = user.Username
        });
    }
}