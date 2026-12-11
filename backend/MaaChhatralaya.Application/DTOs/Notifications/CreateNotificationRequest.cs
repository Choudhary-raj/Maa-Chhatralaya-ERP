namespace MaaChhatralaya.Application.DTOs.Notifications;

public sealed class CreateNotificationRequest
{
    public long UserId { get; set; }

    public string Title { get; set; }
        = string.Empty;

    public string Message { get; set; }
        = string.Empty;
}