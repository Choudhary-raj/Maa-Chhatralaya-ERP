using MaaChhatralaya.Application.DTOs.Rooms;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN,ACCOUNTANT")]
public class RoomController : ControllerBase
{
    private readonly IRoomService _roomService;

    public RoomController(
        IRoomService roomService)
    {
        _roomService = roomService;
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN")]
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

        return Ok(
            ApiResponse<bool>
                .SuccessResponse(
                    true,
                    "Room created successfully."));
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
            return NotFound(
                ApiResponse<object>
                    .FailureResponse(
                        "Room not found."));
        }

        var response = new RoomResponse
        {
            RoomId = room.RoomId,
            TenantId = room.TenantId,
            BranchId = room.BranchId,
            RoomNumber = room.RoomNumber,
            Capacity = room.Capacity,
            IsActive = room.IsActive
        };

        return Ok(
            ApiResponse<RoomResponse>
                .SuccessResponse(
                    response,
                    "Room retrieved successfully."));
    }

    [HttpGet("branch/{branchId:long}")]
    public async Task<IActionResult> GetByBranch(
        long branchId)
    {
        var rooms =
            await _roomService
                .GetByBranchAsync(branchId);

        var response =
            rooms.Select(x =>
                new RoomResponse
                {
                    RoomId = x.RoomId,
                    TenantId = x.TenantId,
                    BranchId = x.BranchId,
                    RoomNumber = x.RoomNumber,
                    Capacity = x.Capacity,
                    IsActive = x.IsActive
                });

        return Ok(
            ApiResponse<IEnumerable<RoomResponse>>
                .SuccessResponse(
                    response,
                    "Rooms retrieved successfully."));
    }

[HttpGet]
public async Task<IActionResult> GetAll()
{
    var rooms =
        await _roomService
            .GetAllAsync();

    var response =
        rooms.Select(x =>
            new RoomResponse
            {
                RoomId = x.RoomId,
                TenantId = x.TenantId,
                BranchId = x.BranchId,
                RoomNumber = x.RoomNumber,
                Capacity = x.Capacity,
                IsActive = x.IsActive
            });

    return Ok(
        ApiResponse<IEnumerable<RoomResponse>>
            .SuccessResponse(
                response,
                "Rooms retrieved successfully."));
}

[Authorize(Roles = "SUPER_ADMIN,ADMIN")]
[HttpPut("{id:long}")]
public async Task<IActionResult> UpdateRoom(
    long id,
    UpdateRoomRequest request)
{
    var room =
        await _roomService
            .GetByIdAsync(id);

    if (room is null)
    {
        return NotFound(
            ApiResponse<object>
                .FailureResponse(
                    "Room not found."));
    }

    room.RoomNumber =
        request.RoomNumber;

    room.Capacity =
        request.Capacity;

    await _roomService
        .UpdateAsync(room);

    return Ok(
        ApiResponse<bool>
            .SuccessResponse(
                true,
                "Room updated successfully."));
}

[Authorize(Roles = "SUPER_ADMIN,ADMIN")]
[HttpPatch("{id:long}/deactivate")]
public async Task<IActionResult> DeactivateRoom(
    long id)
{
    var room =
        await _roomService
            .GetByIdAsync(id);

    if (room is null)
    {
        return NotFound(
            ApiResponse<object>
                .FailureResponse(
                    "Room not found."));
    }

    await _roomService
        .DeactivateAsync(room);

    return Ok(
        ApiResponse<bool>
            .SuccessResponse(
                true,
                "Room deactivated successfully."));
}

}