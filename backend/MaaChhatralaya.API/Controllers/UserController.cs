using System.Linq;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.Users;
using MaaChhatralaya.Application.DTOs;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ICurrentUserService _currentUserService;

    public UserController(
        IUserService userService,
        ICurrentUserService currentUserService)
    {
        _userService = userService;
        _currentUserService = currentUserService;
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        if (id != _currentUserService.UserId &&
            !User.IsInRole("SUPER_ADMIN") &&
            !User.IsInRole("ADMIN"))
        {
            return Forbid();
        }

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
    [Authorize(Policy = PermissionCodes.ManageRoles)]
[HttpPut("assign-role")]
public async Task<IActionResult> AssignRole(
    AssignRoleDto request)
{
    await _userService
        .AssignRoleAsync(
            request.UserId,
            request.RoleId);

    return Ok(
        "Role Assigned Successfully");
}
[Authorize(Roles = "SUPER_ADMIN")]
[HttpPost]
public async Task<IActionResult> CreateUser(
    CreateUserRequestDto request)
{
    var user = new User
    {
        TenantId = request.TenantId,
        Username = request.Username,
        PasswordHash = request.Password,
        FullName = request.FullName,
        Email = request.Email,
        Phone = request.Phone,
        RoleId = request.RoleId,
        IsActive = true,
        CreatedAt = DateTime.UtcNow
    };
    
if (await _userService
    .UsernameExistsAsync(
        request.Username))
{
    return BadRequest(
        "Username already exists");
}

    await _userService.CreateManagedAsync(user);

    return Ok(
        "User Created Successfully");
}
[Authorize(Roles = "SUPER_ADMIN")]
[HttpGet]
public async Task<IActionResult> GetAll()
{
    var users = await _userService
        .GetAllAsync();

    var response = users.Select(user =>
        new UserResponseDto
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

    return Ok(response);
}

[Authorize(Roles = "SUPER_ADMIN")]
[HttpPut("{id:long}")]
public async Task<IActionResult> UpdateUser(
    long id,
    UpdateUserRequestDto request)
{
    var user = await _userService
        .GetByIdAsync(id);

    if (user is null)
    {
        return NotFound();
    }

    user.FullName = request.FullName;
    user.Email = request.Email;
    user.Phone = request.Phone;

    await _userService
        .UpdateAsync(user);

    return Ok(
        "User Updated Successfully");
}

[Authorize(Roles = "SUPER_ADMIN")]
[HttpPatch("{id:long}/deactivate")]
public async Task<IActionResult> DeactivateUser(
    long id)
{
    var user = await _userService
        .GetByIdAsync(id);

    if (user is null)
    {
        return NotFound();
    }

    await _userService
        .DeactivateAsync(user);

    return Ok(
        "User Deactivated Successfully");
}
}