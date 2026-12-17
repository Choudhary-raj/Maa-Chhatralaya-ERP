using MaaChhatralaya.Application.DTOs.Hostels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class HostelController : ControllerBase
{
    private readonly IHostelService _hostelService;

    public HostelController(
        IHostelService hostelService)
    {
        _hostelService = hostelService;
    }

    [Authorize(Roles = "SUPER_ADMIN")]
    [HttpPost]
    public async Task<IActionResult> CreateHostel(
        CreateHostelRequestDto request)
    {
        var hostel = new Hostel
        {
            TenantId = request.TenantId,
            HostelName = request.HostelName,
            HostelCode = request.HostelCode,
            Address = request.Address,
            TimeZone = request.TimeZone ?? Hostel.DefaultTimeZone,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _hostelService.CreateAsync(hostel);

        return Ok("Hostel Created Successfully");
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN,ACCOUNTANT,WARDEN")]
    [HttpGet]
    public async Task<IActionResult> GetAllHostels()
    {
        var hostels = await _hostelService.GetAllAsync();

        return Ok(hostels);
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN,ACCOUNTANT,WARDEN")]
    [HttpGet("{id:long}")]
public async Task<IActionResult> GetById(
    long id)
{
    var hostel = await _hostelService
        .GetByIdAsync(id);

    if (hostel is null)
    {
        return NotFound();
    }

    return Ok(hostel);
}

[Authorize(Roles = "SUPER_ADMIN,ADMIN")]
[HttpPut("{id:long}")]
public async Task<IActionResult> UpdateHostel(
    long id,
    UpdateHostelRequestDto request)
{
    var hostel = await _hostelService
        .GetByIdAsync(id);

    if (hostel is null)
    {
        return NotFound();
    }

    hostel.HostelName = request.HostelName;
    hostel.HostelCode = request.HostelCode;
    hostel.Address = request.Address;

    await _hostelService
        .UpdateAsync(hostel, request.TimeZone);

    return Ok(
        "Hostel Updated Successfully");
}

[Authorize(Roles = "SUPER_ADMIN,ADMIN")]
[HttpPatch("{id:long}/deactivate")]
public async Task<IActionResult> DeactivateHostel(
    long id)
{
    var hostel = await _hostelService
        .GetByIdAsync(id);

    if (hostel is null)
    {
        return NotFound();
    }

    await _hostelService
        .DeactivateAsync(hostel);

    return Ok(
        "Hostel Deactivated Successfully");
}

[Authorize(Roles = "SUPER_ADMIN,ADMIN")]
[HttpPatch("{id:long}/reactivate")]
public async Task<IActionResult> ReactivateHostel(
    long id)
{
    var hostel = await _hostelService
        .GetByIdAsync(id);

    if (hostel is null)
    {
        return NotFound();
    }

    await _hostelService
        .ReactivateAsync(id);

    return Ok(
        "Hostel Reactivated Successfully");
}

}