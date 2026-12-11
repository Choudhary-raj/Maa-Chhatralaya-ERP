using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Services;
using MaaChhatralaya.Infrastructure.Services;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using MaaChhatralaya.Application.DTOs.Auth;
using MaaChhatralaya.Application.DTOs.Users;
using MaaChhatralaya.Application.Security;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class PasswordResetIntegrationTests
{
    private const string GenericForgotPasswordMessage =
        "If the account exists, password reset instructions have been generated.";

    private readonly PostgresFixture _fixture;

    public PasswordResetIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Forgot_password_is_generic_and_only_persists_token_hash()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var existingResponse = await client.PostAsJsonAsync(
            "/api/Auth/forgot-password",
            new ForgotPasswordRequest { UsernameOrEmail = "admin-a" });
        var existingBody = await existingResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, existingResponse.StatusCode);
        Assert.Contains(GenericForgotPasswordMessage, existingBody);

        var rawToken = Assert.IsType<string>(
            factory.EmailService.LastResetToken);
        Assert.DoesNotContain(rawToken, existingBody);

        var unknownResponse = await client.PostAsJsonAsync(
            "/api/Auth/forgot-password",
            new ForgotPasswordRequest { UsernameOrEmail = "missing-user" });
        var unknownBody = await unknownResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, unknownResponse.StatusCode);
        Assert.Equal(existingBody, unknownBody);

        var user = _fixture.Data.Users["admin-a"];
        await using var context = _fixture.CreateDbContext();
        var storedToken = await context.PasswordResetTokens.SingleAsync(
            token => token.UserId == user.UserId);
        var expectedHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

        Assert.Equal(expectedHash, storedToken.TokenHash);
        Assert.NotEqual(rawToken, storedToken.TokenHash);
        Assert.Equal(64, storedToken.TokenHash.Length);
    }

    [Fact]
    public async Task Forgot_password_remains_generic_when_email_delivery_fails()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();
        factory.EmailService.FailDelivery = true;

        using var existingResponse = await client.PostAsJsonAsync(
            "/api/Auth/forgot-password",
            new ForgotPasswordRequest { UsernameOrEmail = "admin-a" });
        using var unknownResponse = await client.PostAsJsonAsync(
            "/api/Auth/forgot-password",
            new ForgotPasswordRequest { UsernameOrEmail = "missing-user" });

        Assert.Equal(HttpStatusCode.OK, existingResponse.StatusCode);
        Assert.Equal(existingResponse.StatusCode, unknownResponse.StatusCode);
        Assert.Equal(await existingResponse.Content.ReadAsStringAsync(),
            await unknownResponse.Content.ReadAsStringAsync());
        Assert.Null(factory.EmailService.LastResetToken);
        await using var context = _fixture.CreateDbContext();
        Assert.Single(await context.PasswordResetTokens.ToListAsync());
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task Forgot_password_uses_postmark_and_keeps_generic_response(HttpStatusCode providerStatus)
    {
        await _fixture.ResetAndSeedAsync();
        string? messageBody = null;
        using var providerClient = new HttpClient(new EmailHandler(async request =>
        {
            messageBody = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(providerStatus);
        }));
        using var factory = new ApiFactory(_fixture.ConnectionString);
        var emailLogger = new CapturingLogger<PostmarkEmailService>();
        var resetLogger = new CapturingLogger<PasswordResetService>();
        using var configuredFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IEmailService>();
                services.AddSingleton<IEmailService>(new PostmarkEmailService(providerClient,
                    new PostmarkEmailSettings("test-key", "sender@example.test", "https://example.test/reset"),
                    emailLogger));
                services.AddSingleton<ILogger<PasswordResetService>>(resetLogger);
            }));
        using var client = configuredFactory.CreateClient();

        using var existing = await client.PostAsJsonAsync("/api/Auth/forgot-password",
            new ForgotPasswordRequest { UsernameOrEmail = "admin-a" });
        using var unknown = await client.PostAsJsonAsync("/api/Auth/forgot-password",
            new ForgotPasswordRequest { UsernameOrEmail = "missing-user" });
        Assert.Equal(HttpStatusCode.OK, existing.StatusCode);
        Assert.Equal(existing.StatusCode, unknown.StatusCode);
        Assert.Equal(await existing.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());

        using var payload = JsonDocument.Parse(Assert.IsType<string>(messageBody));
        Assert.Equal(_fixture.Data.Users["admin-a"].Email, payload.RootElement.GetProperty("To").GetString());
        var text = Assert.IsType<string>(payload.RootElement.GetProperty("TextBody").GetString());
        var link = text.Split("\n\n").Last();
        var token = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(link).Query)["token"].ToString();
        Assert.False(string.IsNullOrEmpty(token));

        if (providerStatus == HttpStatusCode.OK)
        {
            var accepted = Assert.Single(emailLogger.For(MonitoringEvents.EmailAccepted));
            Assert.Equal(200, accepted["ProviderStatusCode"]);
            Assert.Empty(resetLogger.For(MonitoringEvents.EmailDeliveryFailed));
        }
        else
        {
            Assert.Empty(emailLogger.For(MonitoringEvents.EmailAccepted));
            var failed = Assert.Single(resetLogger.For(MonitoringEvents.EmailDeliveryFailed));
            Assert.Equal(EmailDeliveryFailure.Rejected, failed["Failure"]);
            Assert.Equal(503, failed["ProviderStatusCode"]);
        }

        foreach (var entry in emailLogger.Entries.Concat(resetLogger.Entries))
        {
            var logged = entry.Message + string.Join("|", entry.Properties.Values);
            Assert.DoesNotContain(token, logged);
            Assert.DoesNotContain(_fixture.Data.Users["admin-a"].Email!, logged);
            Assert.DoesNotContain("test-key", logged);
        }

        if (providerStatus == HttpStatusCode.OK)
        {
            using var reset = await ResetAsync(client, token);
            Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        }
    }

    [Fact]
    public async Task Reset_changes_password_revokes_refresh_tokens_and_clears_lockout()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var loginResponse = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest
            {
                Username = "admin-a",
                Password = TestDataSeeder.Password
            });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);

        var user = _fixture.Data.Users["admin-a"];
        await using (var context = _fixture.CreateDbContext())
        {
            var storedUser = await context.Users.SingleAsync(
                item => item.UserId == user.UserId);
            storedUser.AccessFailedCount = 5;
            storedUser.LockoutEndAtUtc = DateTime.UtcNow.AddMinutes(10);
            await context.SaveChangesAsync();
        }

        var forgotResponse = await client.PostAsJsonAsync(
            "/api/Auth/forgot-password",
            new ForgotPasswordRequest { UsernameOrEmail = "admin-a" });
        Assert.Equal(HttpStatusCode.OK, forgotResponse.StatusCode);
        var resetToken = Assert.IsType<string>(
            factory.EmailService.LastResetToken);
        var newPassword = "A" + new string('a', 125) + "1!";

        var resetResponse = await client.PostAsJsonAsync(
            "/api/Auth/reset-password",
            new ResetPasswordRequest
            {
                Token = resetToken,
                NewPassword = newPassword
            });
        Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);

        var oldPasswordResponse = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest
            {
                Username = "admin-a",
                Password = TestDataSeeder.Password
            });
        Assert.Equal(HttpStatusCode.Unauthorized, oldPasswordResponse.StatusCode);

        var newPasswordResponse = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest
            {
                Username = "admin-a",
                Password = newPassword
            });
        Assert.Equal(HttpStatusCode.OK, newPasswordResponse.StatusCode);

        var refreshResponse = await client.PostAsJsonAsync(
            "/api/Auth/refresh",
            new RefreshTokenRequest
            {
                RefreshToken = login!.RefreshToken
            });
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);

        await using var verificationContext = _fixture.CreateDbContext();
        var updatedUser = await verificationContext.Users.SingleAsync(
            item => item.UserId == user.UserId);
        var storedResetToken = await verificationContext.PasswordResetTokens
            .SingleAsync(token => token.UserId == user.UserId);

        Assert.Equal(0, updatedUser.AccessFailedCount);
        Assert.Null(updatedUser.LockoutEndAtUtc);
        Assert.NotNull(storedResetToken.UsedAtUtc);
    }

    [Fact]
    public async Task Invalid_expired_and_used_tokens_have_the_same_response()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        await client.PostAsJsonAsync(
            "/api/Auth/forgot-password",
            new ForgotPasswordRequest { UsernameOrEmail = "admin-a" });
        var expiredToken = Assert.IsType<string>(
            factory.EmailService.LastResetToken);

        await using (var context = _fixture.CreateDbContext())
        {
            var token = await context.PasswordResetTokens.SingleAsync();
            token.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);
            await context.SaveChangesAsync();
        }

        var expiredResponse = await ResetAsync(client, expiredToken);
        var invalidResponse = await ResetAsync(client, "not-a-valid-token");

        await _fixture.ResetAndSeedAsync();
        using var usedFactory = new ApiFactory(_fixture.ConnectionString);
        using var usedClient = usedFactory.CreateClient();
        await usedClient.PostAsJsonAsync(
            "/api/Auth/forgot-password",
            new ForgotPasswordRequest { UsernameOrEmail = "admin-a" });
        var validToken = Assert.IsType<string>(
            usedFactory.EmailService.LastResetToken);
        var firstUseResponse = await ResetAsync(usedClient, validToken);
        var reusedResponse = await ResetAsync(usedClient, validToken);

        Assert.Equal(HttpStatusCode.Unauthorized, expiredResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, invalidResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, firstUseResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, reusedResponse.StatusCode);

        var expiredBody = await expiredResponse.Content.ReadAsStringAsync();
        var invalidBody = await invalidResponse.Content.ReadAsStringAsync();
        var reusedBody = await reusedResponse.Content.ReadAsStringAsync();
        Assert.Equal(expiredBody, invalidBody);
        Assert.Equal(expiredBody, reusedBody);
    }

    [Fact]
    public async Task Weak_passwords_are_rejected_for_reset_create_and_change()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        await client.PostAsJsonAsync(
            "/api/Auth/forgot-password",
            new ForgotPasswordRequest { UsernameOrEmail = "admin-a" });
        var resetToken = Assert.IsType<string>(
            factory.EmailService.LastResetToken);

        var resetResponse = await client.PostAsJsonAsync(
            "/api/Auth/reset-password",
            new ResetPasswordRequest
            {
                Token = resetToken,
                NewPassword = "weak"
            });
        Assert.Equal(HttpStatusCode.BadRequest, resetResponse.StatusCode);

        var overlengthResponse = await client.PostAsJsonAsync(
            "/api/Auth/reset-password",
            new ResetPasswordRequest
            {
                Token = resetToken,
                NewPassword = "A" + new string('a', 126) + "1!"
            });
        Assert.Equal(HttpStatusCode.BadRequest, overlengthResponse.StatusCode);

        using var adminClient = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        var createResponse = await adminClient.PostAsJsonAsync(
            "/api/User",
            new CreateUserRequestDto
            {
                TenantId = _fixture.Data.TenantA.TenantId,
                Username = "weak-password-user",
                Password = "weak"
            });
        Assert.Equal(HttpStatusCode.BadRequest, createResponse.StatusCode);

        using var userClient = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var changeResponse = await userClient.PostAsJsonAsync(
            "/api/Auth/change-password",
            new ChangePasswordRequest
            {
                CurrentPassword = TestDataSeeder.Password,
                NewPassword = "weak"
            });
        Assert.Equal(HttpStatusCode.BadRequest, changeResponse.StatusCode);
    }

    [Fact]
    public async Task Change_password_revokes_refresh_sessions()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var loginResponse = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest
            {
                Username = "admin-a",
                Password = TestDataSeeder.Password
            });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);

        using var authenticatedClient = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var newPassword = "ChangedPassword123!";
        var changeResponse = await authenticatedClient.PostAsJsonAsync(
            "/api/Auth/change-password",
            new ChangePasswordRequest
            {
                CurrentPassword = TestDataSeeder.Password,
                NewPassword = newPassword
            });

        Assert.Equal(HttpStatusCode.NoContent, changeResponse.StatusCode);

        var refreshResponse = await client.PostAsJsonAsync(
            "/api/Auth/refresh",
            new RefreshTokenRequest
            {
                RefreshToken = login!.RefreshToken
            });
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);

        var newLoginResponse = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest
            {
                Username = "admin-a",
                Password = newPassword
            });
        Assert.Equal(HttpStatusCode.OK, newLoginResponse.StatusCode);
    }

    [Fact]
    public void Password_hasher_verifies_existing_standard_bcrypt_hashes()
    {
        var legacyHash = BCrypt.Net.BCrypt.HashPassword(
            TestDataSeeder.Password);

        Assert.True(PasswordHasher.Verify(
            TestDataSeeder.Password,
            legacyHash));
    }

    private static Task<HttpResponseMessage> ResetAsync(
        HttpClient client,
        string token)
    {
        return client.PostAsJsonAsync(
            "/api/Auth/reset-password",
            new ResetPasswordRequest
            {
                Token = token,
                NewPassword = "AnotherValid123!"
            });
    }

    private sealed class EmailHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }
}
