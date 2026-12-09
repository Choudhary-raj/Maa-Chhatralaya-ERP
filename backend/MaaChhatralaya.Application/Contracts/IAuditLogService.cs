using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IAuditLogService
{
    Task LogAsync(
        string moduleName,
        string actionName,
        string entityName,
        long entityId,
        string description);

    Task LogForUserAsync(
        long userId,
        long tenantId,
        string moduleName,
        string actionName,
        string entityName,
        long entityId,
        string description);

    Task<List<AuditLog>>
        GetRecentAsync();
}