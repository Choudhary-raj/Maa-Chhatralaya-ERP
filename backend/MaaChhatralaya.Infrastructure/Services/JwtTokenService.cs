using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MaaChhatralaya.Infrastructure.Services;

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtSettings _jwtSettings;

    public JwtTokenService(
        IOptions<JwtSettings> jwtOptions)
    {
        _jwtSettings = jwtOptions.Value;
    }

    public string GenerateToken(User user, long sessionId)
    {
        if (sessionId <= 0)
        {
            throw new InvalidOperationException(
                "Cannot generate a JWT without a valid session ID.");
        }

        var claims = new List<Claim>
{
    new Claim(
        JwtRegisteredClaimNames.Sub,
        user.UserId.ToString()),

    new Claim(
        ClaimTypes.NameIdentifier,
        user.UserId.ToString()),

    new Claim(
        ClaimTypes.Name,
        user.Username),

    new Claim(
        "TenantId",
        user.TenantId.ToString()),

    new Claim(
    "RoleId",
    user.RoleId.ToString()),

new Claim(
    ClaimTypes.Role,
    user.Role?.RoleCode ?? string.Empty)
};
        claims.Add(new Claim("sessionId", sessionId.ToString()));

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                _jwtSettings.Key));

        var credentials =
            new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

        var token =
            new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(
                    _jwtSettings.ExpiryMinutes),
                signingCredentials: credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }
}