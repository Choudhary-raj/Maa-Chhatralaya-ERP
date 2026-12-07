using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FeeCollectionController : ControllerBase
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
            ApiResponse<bool>
                .SuccessResponse(
                    true,
                    "Fee collected successfully."));
    }
}