using MaaChhatralaya.Application.Contracts;

namespace MaaChhatralaya.API.Middlewares;

public sealed class UserSessionValidationMiddleware
{
    private readonly RequestDelegate _next;

    public UserSessionValidationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ISecuritySettingsService securitySettingsService)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var sessionClaim = context.User.FindFirst("sessionId");
            if (sessionClaim is not null &&
                (!long.TryParse(sessionClaim.Value, out var sessionId) ||
                 sessionId <= 0 ||
                 !await securitySettingsService.IsCurrentSessionActiveAsync()))
            {
                context.Response.StatusCode =
                    StatusCodes.Status401Unauthorized;
                return;
            }
        }

        await _next(context);
    }
}
