using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MaaChhatralaya.Application.Services;

public sealed class JwtTokenService : IJwtTokenService
{
    private static readonly HashSet<string> SupportedRoleCodes =
        new(StringComparer.Ordinal)
        {
            "SUPER_ADMIN",
            "ADMIN",
            "WARDEN",
            "ACCOUNTANT",
            "STUDENT"
        };

    private readonly JwtSettings _settings;

    public JwtTokenService(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;
    }

    public string GenerateToken(User user, long sessionId)
    {
        if (sessionId <= 0)
        {
            throw new InvalidOperationException(
                "Cannot generate a JWT without a valid session ID.");
        }

        var roleCode = user.Role?.RoleCode;

        var role = user.Role;
        var isSystemRole = role is not null && role.TenantId is null && role.IsSystemRole &&
            roleCode is not null && SupportedRoleCodes.Contains(roleCode);
        var isTenantRole = role is not null && role.TenantId == user.TenantId && !role.IsSystemRole &&
            !string.IsNullOrWhiteSpace(roleCode) &&
            !SupportedRoleCodes.Contains(roleCode.ToUpperInvariant());

        if (role is null || role.RoleId != user.RoleId || (!isSystemRole && !isTenantRole))
        {
            throw new InvalidOperationException(
                "Cannot generate a JWT for a user with a missing or unsupported role.");
        }

        var claims = new List<Claim>
        {
            new Claim(
                JwtRegisteredClaimNames.Sub,
                user.UserId.ToString()),

            new Claim(
                "tenantId",
                user.TenantId.ToString()),

            new Claim(
                "roleId",
                user.RoleId.ToString()),

            new Claim(
                ClaimTypes.Role,
                roleCode!),

            new Claim(
                "username",
                user.Username)
        };

        claims.Add(new Claim("sessionId", sessionId.ToString()));

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_settings.Key));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_settings.ExpiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }
}