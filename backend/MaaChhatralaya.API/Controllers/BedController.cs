using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Beds;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN,ACCOUNTANT")]
public class BedController : ControllerBase
{
    private readonly IBedService _bedService;

    public BedController(
        IBedService bedService)
    {
        _bedService = bedService;
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN")]
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateBedRequest request)
    {
        var bed = new Bed
        {
            RoomId = request.RoomId,
            BedNumber = request.BedNumber
        };

        await _bedService.CreateAsync(bed);

        return Ok(
            ApiResponse<bool>
                .SuccessResponse(
                    true,
                    "Bed created successfully."));
    }

[HttpGet]
public async Task<IActionResult> GetAll()
{
    var beds =
        await _bedService
            .GetAllAsync();

    var response =
        beds.Select(x =>
            new BedResponse
            {
                BedId = x.BedId,
                TenantId = x.TenantId,
                RoomId = x.RoomId,
                BedNumber = x.BedNumber,
                IsOccupied = x.IsOccupied,
                IsActive = x.IsActive
            });

    return Ok(
        ApiResponse<IEnumerable<BedResponse>>
            .SuccessResponse(
                response,
                "Beds retrieved successfully."));
}

[HttpGet("{id:long}")]
public async Task<IActionResult> GetById(
    long id)
{
    var bed =
        await _bedService
            .GetByIdAsync(id);

    if (bed is null)
    {
        return NotFound(
            ApiResponse<object>
                .FailureResponse(
                    "Bed not found."));
    }

    var response = new BedResponse
    {
        BedId = bed.BedId,
        TenantId = bed.TenantId,
        RoomId = bed.RoomId,
        BedNumber = bed.BedNumber,
        IsOccupied = bed.IsOccupied,
        IsActive = bed.IsActive
    };

    return Ok(
        ApiResponse<BedResponse>
            .SuccessResponse(
                response,
                "Bed retrieved successfully."));
}

[HttpGet("room/{roomId:long}")]
public async Task<IActionResult> GetByRoom(
    long roomId)
{
    var beds =
        await _bedService
            .GetByRoomAsync(roomId);

    var response =
        beds.Select(x =>
            new BedResponse
            {
                BedId = x.BedId,
                TenantId = x.TenantId,
                RoomId = x.RoomId,
                BedNumber = x.BedNumber,
                IsOccupied = x.IsOccupied,
                IsActive = x.IsActive
            });

    return Ok(
        ApiResponse<IEnumerable<BedResponse>>
            .SuccessResponse(
                response,
                "Beds retrieved successfully."));
}

[Authorize(Roles = "SUPER_ADMIN,ADMIN")]
[HttpPut("{id:long}")]
public async Task<IActionResult> Update(
    long id,
    UpdateBedRequest request)
{
    var bed =
        await _bedService
            .GetByIdAsync(id);

    if (bed is null)
    {
        return NotFound(
            ApiResponse<object>
                .FailureResponse(
                    "Bed not found."));
    }

    bed.BedNumber =
        request.BedNumber;

    await _bedService
        .UpdateAsync(bed);

    return Ok(
        ApiResponse<bool>
            .SuccessResponse(
                true,
                "Bed updated successfully."));
}

[Authorize(Roles = "SUPER_ADMIN,ADMIN")]
[HttpPatch("{id:long}/deactivate")]
public async Task<IActionResult> Deactivate(
    long id)
{
    var bed =
        await _bedService
            .GetByIdAsync(id);

    if (bed is null)
    {
        return NotFound(
            ApiResponse<object>
                .FailureResponse(
                    "Bed not found."));
    }

    await _bedService
        .DeactivateAsync(bed);

    return Ok(
        ApiResponse<bool>
            .SuccessResponse(
                true,
                "Bed deactivated successfully."));
}

}
