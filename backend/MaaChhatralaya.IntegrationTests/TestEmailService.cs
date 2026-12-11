using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Common.Exceptions;

namespace MaaChhatralaya.IntegrationTests;

public sealed class TestEmailService : IEmailService
{
    public string? LastResetToken { get; private set; }

    public string? LastEmailAddress { get; private set; }

    public bool FailDelivery { get; set; }

    public Task SendPasswordResetLinkAsync(
        string emailAddress,
        string resetToken)
    {
        if (FailDelivery)
        {
            throw new EmailDeliveryException(EmailDeliveryFailure.Rejected, 503);
        }

        LastEmailAddress = emailAddress;
        LastResetToken = resetToken;
        return Task.CompletedTask;
    }
}
