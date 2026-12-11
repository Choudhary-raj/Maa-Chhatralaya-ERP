using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace MaaChhatralaya.API.Middlewares;

public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _contentSecurityPolicy;

    public SecurityHeadersMiddleware(
        RequestDelegate next,
        IConfiguration configuration)
    {
        _next = next;
        _contentSecurityPolicy =
            configuration["SecurityHeaders:ContentSecurityPolicy"]
            ?? throw new InvalidOperationException(
                "SecurityHeaders:ContentSecurityPolicy must be configured.");
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["X-Frame-Options"] = "DENY";
            context.Response.Headers["Referrer-Policy"] =
                "strict-origin-when-cross-origin";
            context.Response.Headers["Permissions-Policy"] =
                "camera=(), geolocation=(), microphone=()";
            context.Response.Headers["Content-Security-Policy"] =
                _contentSecurityPolicy;

            return Task.CompletedTask;
        });

        await _next(context);
    }
}
