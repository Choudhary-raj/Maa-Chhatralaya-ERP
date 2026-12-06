using MaaChhatralaya.Application.Contracts;
using Microsoft.AspNetCore.Mvc;
using MaaChhatralaya.Application.DTOs;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FeeCollectionController
    : ControllerBase
{
    private readonly IFeeTransactionService _service;

    public FeeCollectionController(
        IFeeTransactionService service)
    {
        _service = service;
    }

    [HttpPost("pay")]
public async Task<IActionResult> Pay(
    CreateFeePaymentDto dto)
{
    await _service.PayFeeAsync(
        dto.TenantId,
        dto.StudentId,
        dto.Amount,
        dto.PaymentMode,
        dto.Remarks);

    return Ok(
        "Fee collected successfully.");
}
}