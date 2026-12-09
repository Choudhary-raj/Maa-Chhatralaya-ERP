using Microsoft.Extensions.DependencyInjection;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.IntegrationTests;

public static class TestJwtTokenFactory
{
    public static string CreateAccessToken(
        IServiceProvider services,
        User user)
    {
        using var scope = services.CreateScope();
        var tokenService =
            scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        return tokenService.GenerateToken(user);
    }
}
