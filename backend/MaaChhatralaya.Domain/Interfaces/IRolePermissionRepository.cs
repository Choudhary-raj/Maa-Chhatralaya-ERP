namespace MaaChhatralaya.Domain.Interfaces;

public interface IRolePermissionRepository
{
    Task<bool> IsGrantedAsync(long userId, long tenantId, long roleId, string permission);
}
