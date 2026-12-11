using System.Net;
using System.Text.Json;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

public sealed class EmailDeliveryTests
{
    [Fact]
    public async Task Postmark_sends_reset_link_in_body_without_tracking()
    {
        string? body = null;
        var handler = new StubHandler(async request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://api.postmarkapp.com/email", request.RequestUri!.ToString());
            Assert.Equal("test-server-key", request.Headers.GetValues("X-Postmark-Server-Token").Single());
            body = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        using var client = new HttpClient(handler);
        var service = new PostmarkEmailService(client,
            new PostmarkEmailSettings("test-server-key", "sender@example.test", "https://example.test/reset?source=app"),
            NullLogger<PostmarkEmailService>.Instance);

        await service.SendPasswordResetLinkAsync("user@example.test", "token+/=");

        using var json = JsonDocument.Parse(Assert.IsType<string>(body));
        Assert.Equal("sender@example.test", json.RootElement.GetProperty("From").GetString());
        Assert.Equal("user@example.test", json.RootElement.GetProperty("To").GetString());
        Assert.Contains("https://example.test/reset?source=app&token=token%2B%2F%3D",
            json.RootElement.GetProperty("TextBody").GetString());
        Assert.False(json.RootElement.GetProperty("TrackOpens").GetBoolean());
        Assert.Equal("None", json.RootElement.GetProperty("TrackLinks").GetString());
        Assert.Equal("outbound", json.RootElement.GetProperty("MessageStream").GetString());
    }

    [Fact]
    public async Task Postmark_rejection_and_transport_failures_are_sanitized()
    {
        using var rejectedClient = new HttpClient(new StubHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)
            {
                Content = new StringContent("sensitive provider response")
            })));
        var settings = new PostmarkEmailSettings("test-server-key", "sender@example.test", "https://example.test/reset");
        var rejected = new PostmarkEmailService(rejectedClient, settings, NullLogger<PostmarkEmailService>.Instance);
        var error = await Assert.ThrowsAsync<EmailDeliveryException>(
            () => rejected.SendPasswordResetLinkAsync("user@example.test", "secret-token"));
        Assert.Equal(EmailDeliveryFailure.Rejected, error.Failure);
        Assert.Equal(401, error.StatusCode);
        Assert.DoesNotContain("sensitive", error.ToString());
        Assert.DoesNotContain("secret-token", error.ToString());

        using var failedClient = new HttpClient(new StubHandler(_ =>
            throw new HttpRequestException("secret-token and test-server-key")));
        var failed = new PostmarkEmailService(failedClient, settings, NullLogger<PostmarkEmailService>.Instance);
        var connectionError = await Assert.ThrowsAsync<EmailDeliveryException>(
            () => failed.SendPasswordResetLinkAsync("user@example.test", "secret-token"));
        Assert.Equal(EmailDeliveryFailure.Connection, connectionError.Failure);
        Assert.DoesNotContain("secret-token", connectionError.ToString());
        Assert.DoesNotContain("test-server-key", connectionError.ToString());
    }

    [Fact]
    public async Task Postmark_timeout_is_a_delivery_failure()
    {
        using var client = new HttpClient(new StubHandler(_ => throw new OperationCanceledException()));
        var service = new PostmarkEmailService(client,
            new PostmarkEmailSettings("test-server-key", "sender@example.test", "https://example.test/reset"),
            NullLogger<PostmarkEmailService>.Instance);

        var error = await Assert.ThrowsAsync<EmailDeliveryException>(
            () => service.SendPasswordResetLinkAsync("user@example.test", "secret-token"));
        Assert.Equal(EmailDeliveryFailure.Timeout, error.Failure);
    }

    [Fact]
    public void Production_requires_valid_postmark_configuration()
    {
        var production = new TestEnvironment { EnvironmentName = "Production" };
        var configuration = ValidConfiguration();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEmailDelivery(configuration, production);
        using (var serviceProvider = services.BuildServiceProvider())
        {
            Assert.IsType<PostmarkEmailService>(serviceProvider.GetRequiredService<IEmailService>());
        }

        foreach (var key in new[] { "Email:Postmark:ServerToken", "Email:Postmark:FromAddress", "PasswordReset:ResetLinkBaseUrl" })
        {
            var invalid = ValidConfiguration();
            invalid[key] = null;
            Assert.Throws<InvalidOperationException>(
                () => new ServiceCollection().AddEmailDelivery(invalid, production));
        }

        configuration["Email:Provider"] = "Logging";
        Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddEmailDelivery(configuration, production));
        configuration["Email:Provider"] = "Postmark";
        configuration["PasswordReset:ResetLinkBaseUrl"] = "https://localhost:3000/reset";
        Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddEmailDelivery(configuration, production));
        configuration["PasswordReset:ResetLinkBaseUrl"] = "https://example.test/reset?token=existing";
        Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddEmailDelivery(configuration, production));
    }

    [Fact]
    public async Task Development_logging_provider_does_not_log_credentials_or_reset_data()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PasswordReset:ResetLinkBaseUrl"] = "https://example.test/reset"
            })
            .Build();
        var environment = new TestEnvironment { EnvironmentName = "Development" };
        var logger = new RecordingLogger<LoggingEmailService>();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<IHostEnvironment>(environment);
        services.AddSingleton<ILogger<LoggingEmailService>>(logger);
        services.AddEmailDelivery(configuration, environment);
        Assert.Contains(services, descriptor =>
            descriptor.ServiceType == typeof(IEmailService) &&
            descriptor.ImplementationType == typeof(LoggingEmailService));

        using var provider = services.BuildServiceProvider();
        await provider.GetRequiredService<IEmailService>().SendPasswordResetLinkAsync(
            "user@example.test", "secret-token");
        Assert.DoesNotContain("secret-token", logger.Message);
        Assert.DoesNotContain("user@example.test", logger.Message);
        Assert.DoesNotContain("http", logger.Message);
    }

    private static IConfigurationRoot ValidConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Email:Provider"] = "Postmark",
            ["Email:Postmark:ServerToken"] = "test-server-key",
            ["Email:Postmark:FromAddress"] = "sender@example.test",
            ["PasswordReset:ResetLinkBaseUrl"] = "https://example.test/reset"
        }).Build();

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "";
        public string ApplicationName { get; set; } = "";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class RecordingLogger<T> : Microsoft.Extensions.Logging.ILogger<T>
    {
        public string Message { get; private set; } = "";
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;
        public void Log<TState>(Microsoft.Extensions.Logging.LogLevel logLevel,
            Microsoft.Extensions.Logging.EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Message = formatter(state, exception);
    }
}
