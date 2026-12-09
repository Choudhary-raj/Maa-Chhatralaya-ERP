using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class StudentService : IStudentService
{
    private readonly IStudentRepository _studentRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditLogService _auditLogService;
    private readonly ISubscriptionService _subscriptionService;

    public StudentService(
        IStudentRepository studentRepository,
        ICurrentUserService currentUserService,
        IAuditLogService auditLogService,
        ISubscriptionService subscriptionService)
    {
        _studentRepository = studentRepository;
        _currentUserService = currentUserService;
        _auditLogService = auditLogService;
        _subscriptionService = subscriptionService;
    }

    public async Task CreateAsync(Student student)
    {
        student.TenantId =
            _currentUserService.TenantId;

        student.IsActive = true;
        student.CreatedAt = DateTime.UtcNow;

        await _subscriptionService.ExecuteCreateWithinQuotaAsync(
            student.TenantId,
            SubscriptionQuota.Students,
            () => _studentRepository.AddAsync(student));

        await _auditLogService.LogAsync(
            "Student",
            "Create",
            "Student",
            student.StudentId,
            $"Student '{student.FullName}' admitted.");
    }

    public async Task<Student?> GetByIdAsync(
        long studentId)
    {
        return await _studentRepository.GetByIdAsync(
            studentId,
            _currentUserService.TenantId);
    }

    public async Task<List<Student>> GetAllAsync()
    {
        return await _studentRepository.GetAllAsync(
            _currentUserService.TenantId);
    }

    public async Task UpdateAsync(
        Student student)
    {
        await _studentRepository.UpdateAsync(student);

        await _auditLogService.LogAsync(
            "Student",
            "Update",
            "Student",
            student.StudentId,
            $"Student '{student.FullName}' updated.");
    }

    public async Task DeactivateAsync(
        Student student)
    {
        await _studentRepository.DeactivateAsync(student);

        await _auditLogService.LogAsync(
            "Student",
            "Deactivate",
            "Student",
            student.StudentId,
            $"Student '{student.FullName}' deactivated.");
    }
}