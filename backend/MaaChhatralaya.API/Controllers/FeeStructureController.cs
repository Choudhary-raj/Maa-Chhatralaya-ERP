using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.DTOs.FeeStructures;
using MaaChhatralaya.Domain.Entities;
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

    [HttpPost]
public async Task<IActionResult> Create(
    FeeStructureRequest request)
{
    await _service.CreateAsync(
        1, // temporary tenantId
        request.Name,
        request.HostelFee,
        request.MessFee,
        request.SecurityFee);

    return Ok(
        ApiResponse<bool>.SuccessResponse(
            true,
            "Fee structure created successfully."));
}

}