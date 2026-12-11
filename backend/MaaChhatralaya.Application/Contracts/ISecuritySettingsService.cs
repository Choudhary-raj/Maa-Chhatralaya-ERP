using MaaChhatralaya.Application.DTOs.Security;

namespace MaaChhatralaya.Application.Contracts;

public interface ISecuritySettingsService
{
    Task<SecurityProfileResponse?> GetProfileAsync();

    Task<bool> ChangePasswordAsync(
        string currentPassword,
        string newPassword);

    Task<IReadOnlyList<UserSessionResponse>> GetActiveSessionsAsync();

    Task<bool> RevokeSessionAsync(long userSessionId);

    Task<bool> RevokeAllOtherSessionsAsync();

    Task<bool> RevokeAllSessionsAsync();

    Task<bool> IsCurrentSessionActiveAsync();
}
