namespace MaaChhatralaya.Application.DTOs.Security;

public sealed class UserSessionResponse
{
    public long UserSessionId { get; init; }

    public string? DeviceName { get; init; }

    public string? IpAddress { get; init; }

    public string? UserAgent { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime LastSeenAtUtc { get; init; }

    public bool IsCurrent { get; init; }
}
