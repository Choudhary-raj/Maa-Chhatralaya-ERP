using System.Text.Json;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;

namespace MaaChhatralaya.API.Middlewares;

public sealed class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(
        RequestDelegate next,
        ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(
                context,
                ex);
        }
    }

    private async Task
        HandleExceptionAsync(
            HttpContext context,
            Exception exception)
    {
        context.Response.ContentType =
            "application/json";

        var response =
            new ErrorResponse
            {
                Success = false,
                Message = "An unexpected error occurred.",
                TraceId =
                    context.TraceIdentifier
            };

        switch (exception)
        {
            case ForbiddenException:
                context.Response.StatusCode = 403;
                response.Message = exception.Message;
                response.ErrorCode = "FORBIDDEN";
                break;

            case NotFoundException:
                context.Response.StatusCode = 404;
                response.Message = exception.Message;
                response.ErrorCode =
                    "NOT_FOUND";
                break;

            case BusinessRuleException:
                context.Response.StatusCode = 409;
                response.Message = exception.Message;
                response.ErrorCode =
                    "BUSINESS_RULE";
                break;

            default:
                context.Response.StatusCode = 500;
                response.ErrorCode =
                    "INTERNAL_SERVER_ERROR";
                _logger.LogError(
                    MonitoringEvents.UnhandledException,
                    exception,
                    "Unhandled exception while processing request. TraceId={TraceId}",
                    context.TraceIdentifier);
                break;
        }

        var json =
            JsonSerializer.Serialize(
                response);

        await context.Response
            .WriteAsync(json);
    }
}