using System.Security.Claims;

using MaaChhatralaya.Application.Common;

using Microsoft.AspNetCore.Http;

namespace MaaChhatralaya.Infrastructure.Services;

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public long UserId
    {
        get
        {
            var value = _httpContextAccessor
                .HttpContext?
                .User
                .FindFirst(
                    ClaimTypes.NameIdentifier)
                ?.Value;

            return string.IsNullOrWhiteSpace(value)
                ? 0
                : long.Parse(value);
        }
    }

    public long TenantId
    {
        get
        {
            var value = _httpContextAccessor
                .HttpContext?
                .User
                .FindFirst("tenantId")
                ?.Value ?? _httpContextAccessor
                .HttpContext?
                .User
                .FindFirst("TenantId")
                ?.Value;

            return string.IsNullOrWhiteSpace(value)
                ? 0
                : long.Parse(value);
        }
    }

    public long RoleId
    {
        get
        {
            var value = _httpContextAccessor
                .HttpContext?
                .User
                .FindFirst("roleId")
                ?.Value ?? _httpContextAccessor
                .HttpContext?
                .User
                .FindFirst("RoleId")
                ?.Value;

            return string.IsNullOrWhiteSpace(value)
                ? 0
                : long.Parse(value);
        }
    }

    public long SessionId
    {
        get
        {
            var value = _httpContextAccessor
                .HttpContext?
                .User
                .FindFirst("sessionId")
                ?.Value;

            return long.TryParse(value, out var sessionId)
                ? sessionId
                : 0;
        }
    }

    public string Username
    {
        get
        {
            var value = _httpContextAccessor
                .HttpContext?
                .User
                .FindFirst("username")
                ?.Value;

            return value ?? string.Empty;
        }
    }
}