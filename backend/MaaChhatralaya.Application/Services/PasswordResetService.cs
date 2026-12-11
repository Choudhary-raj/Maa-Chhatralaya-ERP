using System.Security.Cryptography;
using System.Text;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Security;
using MaaChhatralaya.Application.Validators;
using MaaChhatralaya.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace MaaChhatralaya.Application.Services;

public sealed class PasswordResetService : IPasswordResetService
{
    private static readonly TimeSpan TokenLifetime =
        TimeSpan.FromMinutes(30);

    private readonly IPasswordResetRepository _passwordResetRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(
        IPasswordResetRepository passwordResetRepository,
        IEmailService emailService,
        ILogger<PasswordResetService> logger)
    {
        _passwordResetRepository = passwordResetRepository;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task RequestPasswordResetAsync(string usernameOrEmail)
    {
        if (string.IsNullOrWhiteSpace(usernameOrEmail))
        {
            return;
        }

        var user = await _passwordResetRepository
            .FindEligibleUserAsync(usernameOrEmail.Trim());

        if (user is null || string.IsNullOrWhiteSpace(user.Email))
        {
            return;
        }

        var token = CreateToken();
        var nowUtc = DateTime.UtcNow;
        var created = await _passwordResetRepository.CreateTokenAsync(
            user.UserId,
            user.TenantId,
            HashToken(token),
            nowUtc,
            nowUtc.Add(TokenLifetime));

        if (created)
        {
            try
            {
                await _emailService.SendPasswordResetLinkAsync(user.Email, token);
            }
            catch (EmailDeliveryException exception)
            {
                _logger.LogError(
                    MonitoringEvents.EmailDeliveryFailed,
                    "Password reset email delivery failed. Failure={Failure} ProviderStatusCode={ProviderStatusCode}",
                    exception.Failure,
                    exception.StatusCode);
            }
        }
    }

    public Task<bool> ResetPasswordAsync(string token, string newPassword)
    {
        if (string.IsNullOrEmpty(token) ||
            !PasswordPolicyValidator.IsValid(newPassword))
        {
            return Task.FromResult(false);
        }

        return _passwordResetRepository.ResetPasswordAsync(
            HashToken(token),
            PasswordHasher.Hash(newPassword),
            DateTime.UtcNow);
    }

    private static string CreateToken()
    {
        return Convert.ToBase64String(
                RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string HashToken(string token)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
