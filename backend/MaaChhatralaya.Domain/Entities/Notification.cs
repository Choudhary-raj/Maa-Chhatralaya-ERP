namespace MaaChhatralaya.Domain.Entities;

public class Notification
{
    public long NotificationId { get; set; }

    public long TenantId { get; set; }

    public long UserId { get; set; }

    public string Title { get; set; }
        = string.Empty;

    public string Message { get; set; }
        = string.Empty;

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ReadAt { get; set; }
}