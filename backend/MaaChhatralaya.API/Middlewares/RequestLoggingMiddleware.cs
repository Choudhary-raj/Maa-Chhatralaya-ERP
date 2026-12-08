using System.Diagnostics;

using Serilog;

namespace MaaChhatralaya.API.Middlewares;

public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;

    public RequestLoggingMiddleware(
        RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context)
    {
        var stopwatch =
            Stopwatch.StartNew();

        await _next(context);

        stopwatch.Stop();

        Log.Information(
            "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMilliseconds} ms TraceId={TraceId}",
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds,
            context.TraceIdentifier);
    }
}
