using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Students;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Authorize(Roles = "ADMIN,SUPER_ADMIN")]
[Route("api/number-series/student")]
public sealed class StudentIdentifierSettingsController : ControllerBase
{
    private readonly IStudentIdentifierSettingsService _service;

    public StudentIdentifierSettingsController(IStudentIdentifierSettingsService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Get() =>
        Ok(ApiResponse<StudentIdentifierSettingsResponse>.SuccessResponse(
            await _service.GetAsync()));

    [HttpPut]
    public async Task<IActionResult> Update(UpdateStudentIdentifierSettingsRequest request) =>
        Ok(ApiResponse<StudentIdentifierSettingsResponse>.SuccessResponse(
            await _service.UpdateAsync(request)));
}
