using MaaChhatralaya.Application.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MaaChhatralaya.Infrastructure.Services;

public sealed class LoggingEmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<LoggingEmailService> _logger;

    public LoggingEmailService(
        IConfiguration configuration,
        IHostEnvironment environment,
        ILogger<LoggingEmailService> logger)
    {
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public Task SendPasswordResetLinkAsync(
        string emailAddress,
        string resetToken)
    {
        if (!_environment.IsDevelopment())
        {
            _logger.LogError(
                "Password reset email delivery is not configured for environment {EnvironmentName}.",
                _environment.EnvironmentName);
            return Task.CompletedTask;
        }

        var resetLinkBaseUrl =
            _configuration["PasswordReset:ResetLinkBaseUrl"];
        if (!Uri.TryCreate(
                resetLinkBaseUrl,
                UriKind.Absolute,
                out var resetLinkUri))
        {
            throw new InvalidOperationException(
                "PasswordReset:ResetLinkBaseUrl must be an absolute URL.");
        }

        var separator = string.IsNullOrEmpty(resetLinkUri.Query)
            ? "?"
            : "&";
        var resetLink =
            $"{resetLinkUri}{separator}token={Uri.EscapeDataString(resetToken)}";

        _logger.LogInformation(
            "Password reset link generated: {ResetLink}",
            resetLink);

        return Task.CompletedTask;
    }
}
