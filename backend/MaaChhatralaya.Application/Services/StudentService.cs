using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class StudentService : IStudentService
{
    private readonly IStudentRepository _studentRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly IBedRepository _bedRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditLogService _auditLogService;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IBusinessIdentifierGenerator _identifierGenerator;
    private readonly IBedAllocationRepository _allocationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public StudentService(
        IStudentRepository studentRepository,
        IBranchRepository branchRepository,
        IRoomRepository roomRepository,
        IBedRepository bedRepository,
        ICurrentUserService currentUserService,
        IAuditLogService auditLogService,
        ISubscriptionService subscriptionService,
        IBusinessIdentifierGenerator identifierGenerator,
        IBedAllocationRepository allocationRepository,
        IUnitOfWork unitOfWork)
    {
        _studentRepository = studentRepository;
        _branchRepository = branchRepository;
        _roomRepository = roomRepository;
        _bedRepository = bedRepository;
        _currentUserService = currentUserService;
        _auditLogService = auditLogService;
        _subscriptionService = subscriptionService;
        _identifierGenerator = identifierGenerator;
        _allocationRepository = allocationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task CreateAsync(Student student)
    {
        student.TenantId =
            _currentUserService.TenantId;

        if (student.TenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        if (await _branchRepository.GetByIdAsync(
                student.BranchId, student.TenantId) is null)
        {
            throw new NotFoundException("Branch not found.");
        }

        var room = await _roomRepository.GetByIdAsync(
            student.RoomId, student.TenantId);
        if (room is null)
        {
            throw new NotFoundException("Room not found.");
        }

        if (room.BranchId != student.BranchId)
        {
            throw new BusinessRuleException(
                "The room does not belong to the specified branch.");
        }

        var bed = await _bedRepository.GetByIdAsync(
            student.BedId, student.TenantId);
        if (bed is null)
        {
            throw new NotFoundException("Bed not found.");
        }

        if (bed.RoomId != student.RoomId)
        {
            throw new BusinessRuleException(
                "The bed does not belong to the specified room.");
        }

        student.IsActive = true;
        student.CreatedAt = DateTime.UtcNow;

        await _subscriptionService.ExecuteCreateWithinQuotaAsync(
            student.TenantId,
            SubscriptionQuota.Students,
            async () =>
            {
                student.StudentCode = await _identifierGenerator.GenerateAsync(
                    IdentifierType.Student);
                await _studentRepository.AddAsync(student);
                await _auditLogService.LogAsync(
                    "Student",
                    "Create",
                    "Student",
                    student.StudentId,
                    $"Student '{student.FullName}' admitted.");
            });
    }

    public async Task<Student?> GetByIdAsync(
        long studentId)
    {
        return await _studentRepository.GetByIdAsync(
            studentId,
            _currentUserService.TenantId);
    }

    public async Task<Student?> GetByCodeAsync(
        string studentCode)
    {
        return await _studentRepository.GetByCodeAsync(
            studentCode,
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
        await _studentRepository.UpdateProfileAsync(student);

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
        var tenantId = _currentUserService.TenantId;
        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var current = await _studentRepository.GetByIdForUpdateAsync(
                student.StudentId, tenantId)
                ?? throw new NotFoundException("Student not found.");

            if (await _allocationRepository.GetActiveByStudentIdAsync(
                    current.StudentId, tenantId) is not null)
            {
                throw new BusinessRuleException(
                    "Student must be checked out before deactivation.");
            }

            if (!await _studentRepository.DeactivateAsync(current.StudentId, tenantId))
            {
                throw new NotFoundException("Student not found.");
            }

            await _auditLogService.LogAsync(
                "Student",
                "Deactivate",
                "Student",
                current.StudentId,
                $"Student '{current.FullName}' deactivated.");
        });
    }

    public async Task ReactivateAsync(long studentId)
    {
        var tenantId = _currentUserService.TenantId;
        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var current = await _studentRepository.GetByIdForUpdateAsync(studentId, tenantId)
                ?? throw new NotFoundException("Student not found.");

            if (current.IsActive)
            {
                return;
            }

            if (!await _studentRepository.ReactivateAsync(studentId, tenantId))
            {
                throw new BusinessRuleException("The student could not be reactivated.");
            }

            await _auditLogService.LogAsync(
                "Student",
                "Reactivate",
                "Student",
                current.StudentId,
                $"Student '{current.FullName}' reactivated.");
        });
    }
}