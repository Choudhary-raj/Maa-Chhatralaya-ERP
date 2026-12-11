using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Notifications;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _service;

    public NotificationController(
        INotificationService service)
    {
        _service = service;
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN")]
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateNotificationRequest request)
    {
        var notification = new Notification
        {
            UserId = request.UserId,
            Title = request.Title,
            Message = request.Message
        };

        await _service.CreateAsync(
            notification);

        return Ok(
            ApiResponse<bool>
                .SuccessResponse(
                    true,
                    "Notification created successfully."));
    }

    [HttpGet]
    public async Task<IActionResult> GetMyNotifications()
    {
        var notifications =
            await _service.GetMyNotificationsAsync();

        return Ok(
            ApiResponse<IEnumerable<Notification>>
                .SuccessResponse(
                    notifications,
                    "Notifications retrieved successfully."));
    }

    [HttpPatch("{id:long}/read")]
    public async Task<IActionResult> MarkAsRead(
        long id)
    {
        await _service.MarkAsReadAsync(id);

        return Ok(
            ApiResponse<bool>
                .SuccessResponse(
                    true,
                    "Notification marked as read."));
    }
}