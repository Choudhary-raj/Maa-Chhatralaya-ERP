using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class ComplaintService
    : IComplaintService
{
    private readonly IComplaintRepository _repository;
    private readonly IStudentRepository _studentRepository;

    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;

    public ComplaintService(
    IComplaintRepository repository,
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

    public async Task CreateAsync(
        Complaint complaint)
    {
        var tenantId = GetTenantId();
        var student =
            await _studentRepository.GetByIdAsync(
                complaint.StudentId,
                tenantId);

        if (student is null)
        {
            throw new NotFoundException(
                "Student not found.");
        }

        complaint.TenantId =
            tenantId;

        complaint.Status = "Open";

        complaint.CreatedAt =
            DateTime.UtcNow;

        await _repository.AddAsync(
            complaint);

    await _repository.SaveChangesAsync();
    await _auditLogService.LogAsync(
    "Complaint",
    "Create",
    "Complaint",
    complaint.ComplaintId,
    $"Complaint '{complaint.Title}' created.");
    
    await _notificationService.CreateAsync(
    new Notification
    {
        UserId = 1, // Warden/Admin for now
        Title = "New Complaint",
        Message =
            $"Complaint '{complaint.Title}' has been raised."
    });


    }

    public async Task<Complaint?> GetByIdAsync(
        long complaintId)
    {
        return await _repository.GetByIdAsync(
            complaintId,
            _currentUserService.TenantId);
    }

    public async Task<List<Complaint>>
        GetAllAsync()
    {
        return await _repository.GetAllAsync(
            _currentUserService.TenantId);
    }

    public async Task<List<Complaint>>
        GetByStudentIdAsync(
            long studentId)
    {
        return await _repository.GetByStudentIdAsync(
            studentId,
            _currentUserService.TenantId);
    }

    public async Task ResolveAsync(
        long complaintId)
    {
        var complaint =
            await _repository.GetByIdAsync(
                complaintId,
                _currentUserService.TenantId);

        if (complaint is null)
        {
            throw new Exception(
                "Complaint not found.");
        }

        complaint.Status = "Resolved";

        complaint.ResolvedAt =
            DateTime.UtcNow;

        await _repository.UpdateAsync(
            complaint);

        await _repository.SaveChangesAsync();
        await _auditLogService.LogAsync(
    "Complaint",
    "Resolve",
    "Complaint",
    complaint.ComplaintId,
    $"Complaint '{complaint.Title}' resolved.");

    await _notificationService.CreateAsync(
    new Notification
    {
        UserId = 1,
        Title = "Complaint Resolved",
        Message =
            $"Complaint '{complaint.Title}' has been resolved."
    });

    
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