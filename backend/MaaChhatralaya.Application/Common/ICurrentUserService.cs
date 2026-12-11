namespace MaaChhatralaya.Application.Common;

public interface ICurrentUserService
{
    long UserId { get; }

    long TenantId { get; }

    long RoleId { get; }

    long SessionId { get; }

    string Username { get; }
}