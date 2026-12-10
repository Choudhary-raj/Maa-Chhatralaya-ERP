using Microsoft.Extensions.DependencyInjection;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.IntegrationTests;

public static class TestJwtTokenFactory
{
    public static async Task<string> CreateAccessTokenAsync(
        IServiceProvider services,
        User user)
    {
        await using var scope = services.CreateAsyncScope();
        var refreshTokenService =
            scope.ServiceProvider.GetRequiredService<IRefreshTokenService>();
        var session = await refreshTokenService.IssueAsync(
            user,
            "Integration test",
            null,
            null);
        if (session is null)
        {
            throw new InvalidOperationException(
                "Could not create an integration test session.");
        }

        var tokenService =
            scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        return tokenService.GenerateToken(user, session.UserSessionId);
    }
}
