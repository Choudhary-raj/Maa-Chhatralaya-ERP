using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IAuditLogRepository
{
    Task AddAsync(
        AuditLog auditLog);

    Task<List<AuditLog>>
        GetRecentAsync(
            long tenantId);

    Task SaveChangesAsync();
}
