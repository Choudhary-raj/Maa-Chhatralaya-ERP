using MaaChhatralaya.Application.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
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
        long tenantId,
        long studentId,
        long bedId)
    {
        await _service.AllocateBedAsync(
            tenantId,
            studentId,
            bedId);

        return Ok(
            "Bed allocated successfully.");
    }

    [HttpPost("checkout")]
public async Task<IActionResult> Checkout(
    long tenantId,
    long studentId)
{
    await _service.CheckoutAsync(
        tenantId,
        studentId);

    return Ok(
        "Student checkout successful.");
}
}