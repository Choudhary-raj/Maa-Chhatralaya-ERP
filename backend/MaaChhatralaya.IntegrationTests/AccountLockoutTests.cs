using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using MaaChhatralaya.Application.DTOs.Auth;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class AccountLockoutTests
{
    private readonly PostgresFixture _fixture;

    public AccountLockoutTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Fifth_failed_login_locks_account_and_correct_password_is_rejected()
    {
        await _fixture.ResetAndSeedAsync();
        using var firstFactory =
            new ApiFactory(_fixture.ConnectionString);
        using var firstClient = firstFactory.CreateClient();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var response = await firstClient.PostAsJsonAsync(
                "/api/Auth/login",
                new LoginRequest
                {
                    Username = "admin-a",
                    Password = "WrongPassword!"
                });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        var userId = _fixture.Data.Users["admin-a"].UserId;
        await using (var context = _fixture.CreateDbContext())
        {
            var user = await context.Users.SingleAsync(
                item => item.UserId == userId);

            Assert.Equal(5, user.AccessFailedCount);
            Assert.True(user.LockoutEndAtUtc > DateTime.UtcNow);
        }

        using var secondFactory =
            new ApiFactory(_fixture.ConnectionString);
        using var secondClient = secondFactory.CreateClient();
        var lockedResponse = await secondClient.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest
            {
                Username = "admin-a",
                Password = TestDataSeeder.Password
            });

        Assert.Equal(HttpStatusCode.Unauthorized, lockedResponse.StatusCode);
    }

    [Fact]
    public async Task Correct_login_after_lockout_expiry_resets_failure_state()
    {
        await _fixture.ResetAndSeedAsync();
        var userId = _fixture.Data.Users["admin-a"].UserId;

        await using (var context = _fixture.CreateDbContext())
        {
            var user = await context.Users.SingleAsync(
                item => item.UserId == userId);
            user.AccessFailedCount = 5;
            user.LockoutEndAtUtc = DateTime.UtcNow.AddMinutes(-1);
            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest
            {
                Username = "admin-a",
                Password = TestDataSeeder.Password
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using var verificationContext = _fixture.CreateDbContext();
        var updatedUser = await verificationContext.Users.SingleAsync(
            item => item.UserId == userId);

        Assert.Equal(0, updatedUser.AccessFailedCount);
        Assert.Null(updatedUser.LockoutEndAtUtc);
    }
}
