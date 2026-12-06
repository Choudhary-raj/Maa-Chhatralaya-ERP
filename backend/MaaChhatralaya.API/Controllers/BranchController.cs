using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Beds;

using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BedController : ControllerBase
{
    private readonly IBedService _bedService;

    public BedController(
        IBedService bedService)
    {
        _bedService = bedService;
    }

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

        return Ok("Bed Created Successfully");
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(
        long id)
    {
        var bed =
            await _bedService.GetByIdAsync(id);

        if (bed is null)
        {
            return NotFound();
        }

        return Ok(new BedResponse
        {
            BedId = bed.BedId,
            TenantId = bed.TenantId,
            RoomId = bed.RoomId,
            BedNumber = bed.BedNumber,
            IsOccupied = bed.IsOccupied,
            IsActive = bed.IsActive
        });
    }

    [HttpGet("room/{roomId:long}")]
    public async Task<IActionResult> GetByRoom(
        long roomId)
    {
        var beds =
            await _bedService
                .GetByRoomAsync(roomId);

        return Ok(
            beds.Select(x =>
                new BedResponse
                {
                    BedId = x.BedId,
                    TenantId = x.TenantId,
                    RoomId = x.RoomId,
                    BedNumber = x.BedNumber,
                    IsOccupied = x.IsOccupied,
                    IsActive = x.IsActive
                }));
    }
}