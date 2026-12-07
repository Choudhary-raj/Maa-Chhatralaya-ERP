using System.Text.Json;

using MaaChhatralaya.API.Models;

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
            context.Response.StatusCode = 500;

            context.Response.ContentType =
                "application/json";

            var response =
                new ErrorResponse
                {
                    Success = false,
                    Message = ex.Message
                };

            var json =
                JsonSerializer.Serialize(
                    response);

            await context.Response
                .WriteAsync(json);
        }
    }
}