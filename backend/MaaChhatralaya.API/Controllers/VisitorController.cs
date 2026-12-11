using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Visitors;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN")]
public class VisitorController : ControllerBase
{
    private readonly IVisitorService _visitorService;

    public VisitorController(
        IVisitorService visitorService)
    {
        _visitorService = visitorService;
    }

    [HttpPost("checkin")]
    public async Task<IActionResult> CheckIn(
        VisitorCheckInRequest request)
    {
        var visitor = new Visitor
        {
            StudentId = request.StudentId,
            VisitorName = request.VisitorName,
            MobileNumber = request.MobileNumber,
            Relation = request.Relation,
            Remarks = request.Remarks
        };

        await _visitorService.CheckInAsync(
            visitor);

        return Ok(
            ApiResponse<bool>
                .SuccessResponse(
                    true,
                    "Visitor checked in successfully."));
    }

    [HttpPatch("{id:long}/checkout")]
    public async Task<IActionResult> CheckOut(
        long id)
    {
        await _visitorService
            .CheckOutAsync(id);

        return Ok(
            ApiResponse<bool>
                .SuccessResponse(
                    true,
                    "Visitor checked out successfully."));
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(
        long id)
    {
        var visitor =
            await _visitorService
                .GetByIdAsync(id);

        if (visitor is null)
        {
            return NotFound(
                ApiResponse<object>
                    .FailureResponse(
                        "Visitor not found."));
        }

        return Ok(
            ApiResponse<Visitor>
                .SuccessResponse(
                    visitor,
                    "Visitor retrieved successfully."));
    }

    [HttpGet("student/{studentId:long}")]
    public async Task<IActionResult> GetByStudent(
        long studentId)
    {
        var visitors =
            await _visitorService
                .GetByStudentIdAsync(
                    studentId);

        return Ok(
            ApiResponse<IEnumerable<Visitor>>
                .SuccessResponse(
                    visitors,
                    "Visitors retrieved successfully."));
    }
}