using MaaChhatralaya.Application.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FeeStructureController
    : ControllerBase
{
    private readonly IFeeStructureService _service;

    public FeeStructureController(
        IFeeStructureService service)
    {
        _service = service;
    }

    [HttpPost("create")]
    public async Task<IActionResult> Create(
        long tenantId,
        string name,
        decimal hostelFee,
        decimal messFee,
        decimal securityFee)
    {
        await _service.CreateAsync(
            tenantId,
            name,
            hostelFee,
            messFee,
            securityFee);

        return Ok(
            "Fee structure created successfully.");
    }
}