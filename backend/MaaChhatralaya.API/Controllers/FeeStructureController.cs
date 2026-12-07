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
    CreateFeeStructureRequest request)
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

[HttpGet]
public async Task<IActionResult> GetAll()
{
    var structures =
        await _service.GetAllAsync(1);

    var response = structures.Select(x =>
        new FeeStructureResponse
        {
            Id = x.Id,
            TenantId = x.TenantId,
            Name = x.Name,
            HostelFee = x.HostelFee,
            MessFee = x.MessFee,
            SecurityFee = x.SecurityFee,
            IsActive = x.IsActive
        });

    return Ok(
        ApiResponse<IEnumerable<FeeStructureResponse>>
            .SuccessResponse(
                response,
                "Fee structures retrieved successfully."));
}

[HttpGet("{id:long}")]
public async Task<IActionResult> GetById(
    long id)
{
    var structure =
        await _service.GetByIdAsync(
            id,
            1);

    if (structure is null)
    {
        return NotFound(
            ApiResponse<object>
                .FailureResponse(
                    "Fee structure not found."));
    }

    return Ok(
        ApiResponse<FeeStructureResponse>
            .SuccessResponse(
                new FeeStructureResponse
                {
                    Id = structure.Id,
                    TenantId = structure.TenantId,
                    Name = structure.Name,
                    HostelFee = structure.HostelFee,
                    MessFee = structure.MessFee,
                    SecurityFee = structure.SecurityFee,
                    IsActive = structure.IsActive
                },
                "Fee structure retrieved successfully."));
}

[HttpPut("{id:long}")]
public async Task<IActionResult> Update(
    long id,
    UpdateFeeStructureRequest request)
{
    var structure =
        await _service.GetByIdAsync(
            id,
            1);

    if (structure is null)
    {
        return NotFound(
            ApiResponse<object>
                .FailureResponse(
                    "Fee structure not found."));
    }

    structure.Name =
        request.Name;

    structure.HostelFee =
        request.HostelFee;

    structure.MessFee =
        request.MessFee;

    structure.SecurityFee =
        request.SecurityFee;

    await _service
        .UpdateAsync(structure);

    return Ok(
        ApiResponse<bool>
            .SuccessResponse(
                true,
                "Fee structure updated successfully."));
}

[HttpPatch("{id:long}/deactivate")]
public async Task<IActionResult> Deactivate(
    long id)
{
    var structure =
        await _service.GetByIdAsync(
            id,
            1);

    if (structure is null)
    {
        return NotFound(
            ApiResponse<object>
                .FailureResponse(
                    "Fee structure not found."));
    }

    await _service
        .DeactivateAsync(structure);

    return Ok(
        ApiResponse<bool>
            .SuccessResponse(
                true,
                "Fee structure deactivated successfully."));
}

}