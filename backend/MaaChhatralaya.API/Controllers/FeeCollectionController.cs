using MaaChhatralaya.Application.Contracts;
using Microsoft.AspNetCore.Mvc;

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
        long tenantId,
        long studentId,
        decimal amount,
        string paymentMode,
        string remarks)
    {
        await _service.PayFeeAsync(
            tenantId,
            studentId,
            amount,
            paymentMode,
            remarks);

        return Ok(
            "Fee collected successfully.");
    }
}