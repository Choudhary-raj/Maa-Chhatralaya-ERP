using System.Text.Json;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common.Exceptions;

namespace MaaChhatralaya.API.Middlewares;

public sealed class ExceptionMiddleware
{
    private readonly RequestDelegate _next;

    public ExceptionMiddleware(
        RequestDelegate next)
    {
        _next = next;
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

    private static async Task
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
                Message = exception.Message,
                TraceId =
                    context.TraceIdentifier
            };

        switch (exception)
        {
            case NotFoundException:
                context.Response.StatusCode = 404;
                response.ErrorCode =
                    "NOT_FOUND";
                break;

            case BusinessRuleException:
                context.Response.StatusCode = 409;
                response.ErrorCode =
                    "BUSINESS_RULE";
                break;

            default:
                context.Response.StatusCode = 500;
                response.ErrorCode =
                    "INTERNAL_SERVER_ERROR";
                break;
        }

        var json =
            JsonSerializer.Serialize(
                response);

        await context.Response
            .WriteAsync(json);
    }
}