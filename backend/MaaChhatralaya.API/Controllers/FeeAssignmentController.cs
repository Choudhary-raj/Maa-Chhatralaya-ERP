using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.FeeAssignment;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN,ADMIN,ACCOUNTANT")]
public class FeeAssignmentController : ControllerBase
{
    private readonly IFeeAssignmentService
        _service;

    public FeeAssignmentController(
        IFeeAssignmentService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult>
        Assign(
            AssignFeeStructureRequest request)
    {
        await _service.AssignAsync(
            request);

        return Ok(
            "Fee structure assigned successfully.");
    }
}