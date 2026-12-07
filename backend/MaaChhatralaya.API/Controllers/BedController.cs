using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.API.Models;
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

}
