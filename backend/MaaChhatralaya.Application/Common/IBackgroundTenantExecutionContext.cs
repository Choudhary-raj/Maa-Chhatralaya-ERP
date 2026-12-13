namespace MaaChhatralaya.Application.Common;

public interface IBackgroundTenantExecutionContext
    : ITenantExecutionContext
{
    void SetTenantId(long tenantId);
}
