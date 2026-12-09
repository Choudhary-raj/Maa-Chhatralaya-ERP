namespace MaaChhatralaya.Application.DTOs.Security;

public sealed class SecurityProfileResponse
{
    public DateTime? LastPasswordChangeUtc { get; init; }

    public bool AccountLocked { get; init; }

    public int FailedLoginAttempts { get; init; }

    public int ActiveSessionCount { get; init; }
}
