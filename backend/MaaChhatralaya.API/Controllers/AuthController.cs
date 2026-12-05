using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Auth;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;

    public AuthController(
        IUserService userService)
    {
        _userService = userService;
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

        return Ok(new LoginResponse
        {
            Token = "LOGIN_SUCCESS"
        });
    }
}