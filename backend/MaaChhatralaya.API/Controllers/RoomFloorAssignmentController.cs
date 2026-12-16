using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Rooms;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/Room")]
public sealed class RoomFloorAssignmentController : ControllerBase
{
    private readonly IRoomService _roomService;

    public RoomFloorAssignmentController(IRoomService roomService)
    {
        _roomService = roomService;
    }

    [Authorize(Policy = PermissionCodes.AssignRoomFloor)]
    [HttpPatch("{id:long}/floor")]
    public async Task<IActionResult> AssignFloor(
        long id,
        AssignRoomFloorRequest request)
    {
        await _roomService.AssignFloorAsync(id, request.FloorId);

        return Ok(
            ApiResponse<bool>.SuccessResponse(
                true,
                "Room floor assignment updated successfully."));
    }
}
