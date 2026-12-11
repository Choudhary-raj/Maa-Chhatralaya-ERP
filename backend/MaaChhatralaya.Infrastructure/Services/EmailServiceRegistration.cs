using System.Net;
using System.Net.Mail;
using MaaChhatralaya.Application.Contracts;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MaaChhatralaya.Infrastructure.Services;

public static class EmailServiceRegistration
{
    public static IServiceCollection AddEmailDelivery(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var provider = configuration["Email:Provider"];
        if (string.IsNullOrWhiteSpace(provider))
        {
            provider = environment.IsDevelopment() || environment.IsEnvironment("Testing")
                ? "Logging"
                : "Postmark";
        }

        if (provider.Equals("Logging", StringComparison.OrdinalIgnoreCase))
        {
            if (!environment.IsDevelopment() && !environment.IsEnvironment("Testing"))
            {
                throw new InvalidOperationException(
                    "The logging email provider is only available in Development and Testing.");
            }

            services.AddScoped<IEmailService, LoggingEmailService>();
            return services;
        }

        if (!provider.Equals("Postmark", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Email:Provider must be Postmark or Logging.");
        }

        var token = configuration["Email:Postmark:ServerToken"];
        var from = configuration["Email:Postmark:FromAddress"];
        var resetUrl = configuration["PasswordReset:ResetLinkBaseUrl"];
        if (string.IsNullOrWhiteSpace(token) || token.Any(char.IsWhiteSpace) ||
            token.Any(char.IsControl))
        {
            throw new InvalidOperationException("Email:Postmark:ServerToken must be configured.");
        }

        if (string.IsNullOrWhiteSpace(from) ||
            !MailAddress.TryCreate(from, out var fromAddress) ||
            !string.Equals(from, fromAddress.Address, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Email:Postmark:FromAddress must be a valid email address.");
        }

        if (!Uri.TryCreate(resetUrl, UriKind.Absolute, out var resetUri) ||
            resetUri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(resetUri.UserInfo) ||
            !string.IsNullOrEmpty(resetUri.Fragment) ||
            QueryHelpers.ParseQuery(resetUri.Query).ContainsKey("token") ||
            (environment.IsProduction() &&
                (resetUri.IsLoopback ||
                 resetUri.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) ||
                 (IPAddress.TryParse(resetUri.Host, out var ip) && IPAddress.IsLoopback(ip)))))
        {
            throw new InvalidOperationException(
                "PasswordReset:ResetLinkBaseUrl must be an HTTPS URL without credentials, a fragment, or a token parameter; Production cannot use localhost.");
        }

        services.AddSingleton(new PostmarkEmailSettings(token, from, resetUri.AbsoluteUri));
        services.AddHttpClient<IEmailService, PostmarkEmailService>(client =>
            client.Timeout = TimeSpan.FromSeconds(10))
            .RedactLoggedHeaders(_ => true)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false
            });
        return services;
    }
}
