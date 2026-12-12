using MaaChhatralaya.Application.Common;

namespace MaaChhatralaya.Infrastructure.Services;

public sealed class RequestTenantExecutionContext
    : IBackgroundTenantExecutionContext
{
    private readonly ICurrentUserService _currentUserService;
    private long? _backgroundTenantId;

    public RequestTenantExecutionContext(
        ICurrentUserService currentUserService)
    {
        _currentUserService = currentUserService;
    }

    public long TenantId =>
        _backgroundTenantId ?? _currentUserService.TenantId;

    public void SetTenantId(long tenantId)
    {
        if (tenantId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (_backgroundTenantId.HasValue)
        {
            throw new InvalidOperationException(
                "The background tenant context is already set.");
        }

        _backgroundTenantId = tenantId;
    }
}
