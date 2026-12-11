using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN")]
public class AuditLogController : ControllerBase
{
    private readonly IAuditLogService _auditLogService;

    public AuditLogController(
        IAuditLogService auditLogService)
    {
        _auditLogService = auditLogService;
    }

    [HttpGet("recent")]
    public async Task<IActionResult> GetRecent()
    {
        var logs =
            await _auditLogService
                .GetRecentAsync();

        return Ok(
            ApiResponse<IEnumerable<AuditLog>>
                .SuccessResponse(
                    logs,
                    "Audit logs retrieved successfully."));
    }
}