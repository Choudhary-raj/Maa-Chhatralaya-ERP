using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Recovery;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RecoveryCaseController
    : ControllerBase
{
    private readonly IRecoveryCaseService
        _service;

    public RecoveryCaseController(
        IRecoveryCaseService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateRecoveryCaseRequest request)
    {
        await _service.CreateAsync(
            request);

        return Ok(
            "Recovery case created successfully.");
    }


    [HttpGet]
public async Task<IActionResult>
    GetAll()
{
    var result =
        await _service
            .GetAllAsync();

    return Ok(result);
}
[HttpPut("{id}/status")]
public async Task<IActionResult>
    UpdateStatus(
        long id,
        UpdateRecoveryStatusRequest request)
{
    await _service
        .UpdateStatusAsync(
            id,
            request);

    return Ok(
        "Recovery status updated successfully.");
}

[HttpGet("dashboard")]
public async Task<IActionResult>
    GetDashboard()
{
    var result =
        await _service
            .GetDashboardAsync();

    return Ok(result);
}




}