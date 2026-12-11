using MaaChhatralaya.Application.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN")]
public class BedAllocationController : ControllerBase
{
    private readonly IBedAllocationService _service;

    public BedAllocationController(
        IBedAllocationService service)
    {
        _service = service;
    }

    [HttpPost("allocate")]
    public async Task<IActionResult> Allocate(
        long studentId,
        long bedId)
    {
        await _service.AllocateBedAsync(
            studentId,
            bedId);

        return Ok(
            "Bed allocated successfully.");
    }

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout(
        long studentId)
    {
        await _service.CheckoutAsync(
            studentId);

        return Ok(
            "Student checkout successful.");
    }
}