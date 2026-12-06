using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Rooms;

using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RoomController : ControllerBase
{
    private readonly IRoomService _roomService;

    public RoomController(
        IRoomService roomService)
    {
        _roomService = roomService;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        CreateRoomRequest request)
    {
        var room = new Room
        {
            BranchId = request.BranchId,
            RoomNumber = request.RoomNumber,
            Capacity = request.Capacity
        };

        await _roomService.CreateAsync(room);

        return Ok("Room Created Successfully");
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(
        long id)
    {
        var room =
            await _roomService
                .GetByIdAsync(id);

        if (room is null)
        {
            return NotFound();
        }

        return Ok(new RoomResponse
        {
            RoomId = room.RoomId,
            TenantId = room.TenantId,
            BranchId = room.BranchId,
            RoomNumber = room.RoomNumber,
            Capacity = room.Capacity,
            IsActive = room.IsActive
        });
    }

    [HttpGet("branch/{branchId:long}")]
    public async Task<IActionResult> GetByBranch(
        long branchId)
    {
        var rooms =
            await _roomService
                .GetByBranchAsync(branchId);

        return Ok(
            rooms.Select(x =>
                new RoomResponse
                {
                    RoomId = x.RoomId,
                    TenantId = x.TenantId,
                    BranchId = x.BranchId,
                    RoomNumber = x.RoomNumber,
                    Capacity = x.Capacity,
                    IsActive = x.IsActive
                }));
    }
}