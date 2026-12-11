using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;

namespace MaaChhatralaya.Infrastructure.Services;

public sealed class PostmarkEmailSettings(
    string serverToken,
    string fromAddress,
    string resetLinkBaseUrl)
{
    public string ServerToken { get; } = serverToken;
    public string FromAddress { get; } = fromAddress;
    public string ResetLinkBaseUrl { get; } = resetLinkBaseUrl;
}

public sealed class PostmarkEmailService(
    HttpClient client,
    PostmarkEmailSettings settings,
    ILogger<PostmarkEmailService> logger) : IEmailService
{
    public async Task SendPasswordResetLinkAsync(string emailAddress, string resetToken)
    {
        var resetLink = QueryHelpers.AddQueryString(
            settings.ResetLinkBaseUrl, "token", resetToken);

        using var request = new HttpRequestMessage(
            HttpMethod.Post, "https://api.postmarkapp.com/email");
        request.Headers.Add("X-Postmark-Server-Token", settings.ServerToken);
        request.Headers.Accept.ParseAdd("application/json");
        request.Content = JsonContent.Create(new
        {
            From = settings.FromAddress,
            To = emailAddress,
            Subject = "Reset your password",
            TextBody = $"Use this link to reset your password. It expires in 30 minutes:\n\n{resetLink}",
            MessageStream = "outbound",
            TrackOpens = false,
            TrackLinks = "None"
        }, options: new JsonSerializerOptions());

        try
        {
            var stopwatch = Stopwatch.StartNew();
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            if (!response.IsSuccessStatusCode)
            {
                throw new EmailDeliveryException(
                    EmailDeliveryFailure.Rejected, (int)response.StatusCode);
            }

            // Provider acceptance only; delivery and bounces are tracked in Postmark.
            logger.LogInformation(
                MonitoringEvents.EmailAccepted,
                "Email accepted by provider. Provider={Provider} ProviderStatusCode={ProviderStatusCode} ElapsedMilliseconds={ElapsedMilliseconds}",
                "Postmark",
                (int)response.StatusCode,
                stopwatch.ElapsedMilliseconds);
        }
        catch (HttpRequestException)
        {
            throw new EmailDeliveryException(EmailDeliveryFailure.Connection);
        }
        catch (OperationCanceledException)
        {
            throw new EmailDeliveryException(EmailDeliveryFailure.Timeout);
        }
    }
}
