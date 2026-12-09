using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class VisitorService : IVisitorService
{
    private readonly IVisitorRepository _repository;
    private readonly IStudentRepository _studentRepository;

    private readonly ICurrentUserService _currentUserService;

    private readonly IAuditLogService _auditLogService;

    private readonly INotificationService _notificationService;

    public VisitorService(
        IVisitorRepository repository,
        IStudentRepository studentRepository,
        ICurrentUserService currentUserService,
        IAuditLogService auditLogService,
        INotificationService notificationService)
    {
        _repository = repository;
        _studentRepository = studentRepository;
        _currentUserService = currentUserService;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
    }

    public async Task CheckInAsync(
        Visitor visitor)
    {
        var tenantId = GetTenantId();
        var student =
            await _studentRepository.GetByIdAsync(
                visitor.StudentId,
                tenantId);

        if (student is null)
        {
            throw new NotFoundException(
                "Student not found.");
        }

        visitor.TenantId =
            tenantId;

        visitor.EntryTime =
            DateTime.UtcNow;

        visitor.IsInsideCampus = true;

        visitor.CreatedAt =
            DateTime.UtcNow;

        await _repository.AddAsync(visitor);

        await _repository.SaveChangesAsync();

        await _auditLogService.LogAsync(
            "Visitor",
            "CheckIn",
            "Visitor",
            visitor.VisitorId,
            $"Visitor '{visitor.VisitorName}' checked in.");

        await _notificationService.CreateAsync(
            new Notification
            {
                UserId = 1,
                Title = "Visitor Check-In",
                Message =
                    $"Visitor '{visitor.VisitorName}' entered hostel."
            });
    }

    public async Task CheckOutAsync(
        long visitorId)
    {
        var visitor =
            await _repository.GetByIdAsync(
                visitorId,
                _currentUserService.TenantId);

        if (visitor is null)
        {
            throw new Exception(
                "Visitor not found.");
        }

        visitor.ExitTime =
            DateTime.UtcNow;

        visitor.IsInsideCampus = false;

        await _repository.UpdateAsync(visitor);

        await _repository.SaveChangesAsync();

        await _auditLogService.LogAsync(
            "Visitor",
            "CheckOut",
            "Visitor",
            visitor.VisitorId,
            $"Visitor '{visitor.VisitorName}' checked out.");
    }

    public async Task<Visitor?> GetByIdAsync(
        long visitorId)
    {
        return await _repository.GetByIdAsync(
            visitorId,
            _currentUserService.TenantId);
    }

    public async Task<List<Visitor>>
        GetByStudentIdAsync(
            long studentId)
    {
        return await _repository.GetByStudentIdAsync(
            studentId,
            _currentUserService.TenantId);
    }

    private long GetTenantId()
    {
        var tenantId = _currentUserService.TenantId;

        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
            "The authenticated user does not have a valid tenant context.");
        }

        return tenantId;
    }
}