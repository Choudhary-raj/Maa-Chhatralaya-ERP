using MaaChhatralaya.Application.Contracts;
using Microsoft.Extensions.Logging;

namespace MaaChhatralaya.Infrastructure.Services;

public sealed class LoggingEmailService(
    ILogger<LoggingEmailService> logger) : IEmailService
{
    public Task SendPasswordResetLinkAsync(string emailAddress, string resetToken)
    {
        logger.LogInformation("Development password reset email was not sent.");
        return Task.CompletedTask;
    }
}
