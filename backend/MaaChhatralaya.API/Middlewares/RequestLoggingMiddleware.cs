using System.Diagnostics;

using MaaChhatralaya.Application.Common;

namespace MaaChhatralaya.API.Middlewares;

public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context)
    {
        using var scope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["TraceId"] = context.TraceIdentifier,
            ["ClientIp"] = context.Connection.RemoteIpAddress?.ToString()
        });

        var stopwatch =
            Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        catch
        {
            // The exception escaped the exception middleware (for example, after the
            // response started); record the request as failed before rethrowing.
            stopwatch.Stop();
            Write(context, StatusCodes.Status500InternalServerError, stopwatch.ElapsedMilliseconds);
            throw;
        }

        stopwatch.Stop();
        Write(context, context.Response.StatusCode, stopwatch.ElapsedMilliseconds);
    }

    private void Write(HttpContext context, int statusCode, long elapsedMilliseconds)
    {
        _logger.Log(
            statusCode >= StatusCodes.Status500InternalServerError ? LogLevel.Error : LogLevel.Information,
            MonitoringEvents.HttpRequestCompleted,
            "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMilliseconds} ms TraceId={TraceId}",
            context.Request.Method,
            context.Request.Path.Value,
            statusCode,
            elapsedMilliseconds,
            context.TraceIdentifier);
    }
}
