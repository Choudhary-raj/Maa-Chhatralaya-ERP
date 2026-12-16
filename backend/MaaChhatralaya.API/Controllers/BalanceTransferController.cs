using System.ComponentModel.DataAnnotations;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.BalanceTransfer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/students/{studentId:long}/balance-transfers")]
[Authorize(Policy = PermissionCodes.TransferBalance)]
public sealed class BalanceTransferController : ControllerBase
{
    private readonly IBalanceTransferService _service;

    public BalanceTransferController(IBalanceTransferService service) => _service = service;

    [HttpGet("preview")]
    public async Task<ActionResult<ApiResponse<BalanceTransferPreview>>> Preview(
        [Range(typeof(long), "1", "9223372036854775807")] long studentId,
        [FromQuery, Range(typeof(long), "1", "9223372036854775807")] long sourceBranchId,
        [FromQuery, Range(typeof(long), "1", "9223372036854775807")] long destinationBranchId)
    {
        var result = await _service.PreviewAsync(studentId, sourceBranchId, destinationBranchId);
        return Ok(ApiResponse<BalanceTransferPreview>.SuccessResponse(result));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<BalanceTransferResponse>>> Execute(
        [Range(typeof(long), "1", "9223372036854775807")] long studentId,
        BalanceTransferRequest request)
    {
        var result = await _service.ExecuteAsync(studentId, request);
        return Ok(ApiResponse<BalanceTransferResponse>.SuccessResponse(result));
    }
}
