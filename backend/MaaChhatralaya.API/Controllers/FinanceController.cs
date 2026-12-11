using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN,ADMIN,ACCOUNTANT")]
public class FinanceController : ControllerBase
{
    private readonly IFinanceService _service;

    public FinanceController(
        IFinanceService service)
    {
        _service = service;
    }

    [HttpGet("student/{studentId}")]
    public async Task<IActionResult>
        GetStudentLedger(
            long studentId)
    {
        var data =
            await _service
                .GetStudentLedgerAsync(
                    studentId);

        return Ok(
            new ApiResponse<StudentLedgerDto>
            {
                Success = true,
                Message =
                    "Student ledger retrieved successfully.",
                Data = data
            });
    }
}