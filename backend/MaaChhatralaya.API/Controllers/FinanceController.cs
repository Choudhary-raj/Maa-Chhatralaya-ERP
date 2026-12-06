using MaaChhatralaya.Application.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FinanceController
    : ControllerBase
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

        return Ok(data);
    }
}