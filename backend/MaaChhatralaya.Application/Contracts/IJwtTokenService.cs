using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IJwtTokenService
{
    string GenerateToken(User user, long? sessionId = null);
}