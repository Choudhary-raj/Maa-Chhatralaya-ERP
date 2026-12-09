namespace MaaChhatralaya.Application.Contracts;

public interface IPasswordResetService
{
    Task RequestPasswordResetAsync(string usernameOrEmail);

    Task<bool> ResetPasswordAsync(string token, string newPassword);
}
