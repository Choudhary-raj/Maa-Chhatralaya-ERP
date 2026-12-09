using MaaChhatralaya.Application.Contracts;

namespace MaaChhatralaya.IntegrationTests;

public sealed class TestEmailService : IEmailService
{
    public string? LastResetToken { get; private set; }

    public string? LastEmailAddress { get; private set; }

    public Task SendPasswordResetLinkAsync(
        string emailAddress,
        string resetToken)
    {
        LastEmailAddress = emailAddress;
        LastResetToken = resetToken;
        return Task.CompletedTask;
    }
}
