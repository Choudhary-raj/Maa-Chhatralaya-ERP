using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Users;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var user = await _userService.GetByIdAsync(id);

        if (user is null)
        {
            return NotFound();
        }

        return Ok(new UserResponseDto
        {
            UserId = user.UserId,
            TenantId = user.TenantId,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Phone = user.Phone ?? string.Empty,
            RoleId = user.RoleId,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        });
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpGet("admin-test")]
    public IActionResult AdminTest()
    {
        return Ok("SUPER_ADMIN Access Granted");
    }
}