namespace MaaChhatralaya.API.Middlewares;

public static class RequestLoggingMiddlewareExtensions
{
    public static IApplicationBuilder
        UseRequestLoggingMiddleware(
            this IApplicationBuilder app)
    {
        return app.UseMiddleware<
            RequestLoggingMiddleware>();
    }
}