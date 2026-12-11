using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace MaaChhatralaya.API.Middlewares;

public sealed class ForwardedHeaderAuditMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ForwardedHeadersOptions _forwardedHeadersOptions;
    private readonly ILogger<ForwardedHeaderAuditMiddleware> _logger;

    public ForwardedHeaderAuditMiddleware(
        RequestDelegate next,
        IOptions<ForwardedHeadersOptions> forwardedHeadersOptions,
        ILogger<ForwardedHeaderAuditMiddleware> logger)
    {
        _next = next;
        _forwardedHeadersOptions = forwardedHeadersOptions.Value;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var hasForwardedFor =
            context.Request.Headers.TryGetValue("X-Forwarded-For", out var forwardedFor);
        var hasForwardedProto =
            context.Request.Headers.TryGetValue("X-Forwarded-Proto", out var forwardedProto);

        if (!hasForwardedFor && !hasForwardedProto)
        {
            await _next(context);
            return;
        }

        var remoteAddress = context.Connection.RemoteIpAddress;
        if (!IsKnownProxy(remoteAddress))
        {
            _logger.LogWarning(
                "Forwarded headers were received from an untrusted peer {RemoteIpAddress}; the values will not be trusted.",
                remoteAddress?.ToString() ?? "unknown");
        }

        if (hasForwardedFor && !ContainsOnlyIpAddresses(forwardedFor))
        {
            _logger.LogWarning(
                "Invalid X-Forwarded-For syntax received from peer {RemoteIpAddress}.",
                remoteAddress?.ToString() ?? "unknown");
        }

        if (hasForwardedProto && !ContainsOnlyHttpSchemes(forwardedProto))
        {
            _logger.LogWarning(
                "Invalid X-Forwarded-Proto syntax received from peer {RemoteIpAddress}.",
                remoteAddress?.ToString() ?? "unknown");
        }

        await _next(context);
    }

    private bool IsKnownProxy(IPAddress? remoteAddress)
    {
        if (remoteAddress is null)
        {
            return false;
        }

        var address = remoteAddress.IsIPv4MappedToIPv6
            ? remoteAddress.MapToIPv4()
            : remoteAddress;

        return _forwardedHeadersOptions.KnownProxies.Contains(address) ||
               _forwardedHeadersOptions.KnownIPNetworks.Any(
                   network => network.Contains(address));
    }

    private static bool ContainsOnlyIpAddresses(StringValues values) =>
        ContainsOnly(values, value => IPAddress.TryParse(value, out _));

    private static bool ContainsOnlyHttpSchemes(StringValues values) =>
        ContainsOnly(
            values,
            value => string.Equals(value, "http", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(value, "https", StringComparison.OrdinalIgnoreCase));

    private static bool ContainsOnly(
        StringValues values,
        Func<string, bool> isValid)
    {
        var entries = values.ToString().Split(',');
        return entries.Length > 0 &&
               entries.All(entry => isValid(entry.Trim()));
    }
}
