using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class AuditLogService
    : IAuditLogService
{
    private readonly IAuditLogRepository _repository;

    private readonly ICurrentUserService _currentUserService;

    public AuditLogService(
        IAuditLogRepository repository,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _currentUserService = currentUserService;
    }

    public async Task LogAsync(
        string moduleName,
        string actionName,
        string entityName,
        long entityId,
        string description)
    {
        var auditLog = new AuditLog
        {
            TenantId = _currentUserService.TenantId,
            UserId = _currentUserService.UserId,
            ModuleName = moduleName,
            ActionName = actionName,
            EntityName = entityName,
            EntityId = entityId,
            Description = description,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(auditLog);

        await _repository.SaveChangesAsync();
    }

    public async Task LogForUserAsync(
        long userId,
        long tenantId,
        string moduleName,
        string actionName,
        string entityName,
        long entityId,
        string description)
    {
        var auditLog = new AuditLog
        {
            TenantId = tenantId,
            UserId = userId,
            ModuleName = moduleName,
            ActionName = actionName,
            EntityName = entityName,
            EntityId = entityId,
            Description = description,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(auditLog);
        await _repository.SaveChangesAsync();
    }

    public async Task<List<AuditLog>>
        GetRecentAsync()
    {
        return await _repository.GetRecentAsync(
            _currentUserService.TenantId);
    }
}
