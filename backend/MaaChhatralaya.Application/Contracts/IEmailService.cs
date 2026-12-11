namespace MaaChhatralaya.Application.Contracts;

public interface IEmailService
{
    Task SendPasswordResetLinkAsync(string emailAddress, string resetToken);
}
