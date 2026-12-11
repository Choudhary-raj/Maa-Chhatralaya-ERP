using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN,ADMIN,ACCOUNTANT")]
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

    [HttpGet("student/{studentId:long}")]
    public async Task<IActionResult> GetByStudent(
        long studentId)
    {
        var transactions =
            await _service
                .GetByStudentIdAsync(
                    studentId);

        return Ok(
            ApiResponse<IEnumerable<FeeTransaction>>
                .SuccessResponse(
                    transactions,
                    "Fee history retrieved successfully."));
    }
}