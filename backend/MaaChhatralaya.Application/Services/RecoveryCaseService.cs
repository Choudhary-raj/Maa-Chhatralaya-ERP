using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Recovery;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class RecoveryCaseService
    : IRecoveryCaseService
{
    private readonly IRecoveryCaseRepository
        _repository;

    private readonly IStudentRepository
        _studentRepository;

    private readonly ICurrentUserService
        _currentUserService;

    private readonly INotificationService
        _notificationService;

    private readonly IAuditLogService
        _auditLogService;

    public RecoveryCaseService(
        IRecoveryCaseRepository repository,
        IStudentRepository studentRepository,
        ICurrentUserService currentUserService,
        INotificationService notificationService,
        IAuditLogService auditLogService)
    {
        _repository = repository;
        _studentRepository = studentRepository;

        _currentUserService =
            currentUserService;

        _notificationService =
            notificationService;

        _auditLogService =
            auditLogService;
    }

    public async Task CreateAsync(
        CreateRecoveryCaseRequest request)
    {
        var tenantId = GetTenantId();
        var student =
            await _studentRepository.GetByIdAsync(
                request.StudentId,
                tenantId);

        if (student is null)
        {
            throw new NotFoundException(
                "Student not found.");
        }

        var recoveryCase =
            new RecoveryCase
            {
                TenantId = tenantId,

                StudentId =
                    request.StudentId,

                PendingAmount =
                    request.PendingAmount,

                Notes =
                    request.Notes,

                Status = "Pending",

                CreatedAt =
                    DateTime.UtcNow,

                CreatedByUserId =
                    _currentUserService.UserId
            };

        await _repository
            .AddAsync(recoveryCase);

        await _repository
            .SaveChangesAsync();

        await _notificationService
            .CreateAsync(
                new Notification
                {
                    UserId =
                        _currentUserService.UserId,

                    Title =
                        "Recovery Case Created",

                    Message =
                        $"Recovery case created for Student ID {request.StudentId} with pending amount ₹{request.PendingAmount}."
                });

        await _auditLogService.LogAsync(
            moduleName: "Recovery",
            actionName: "Create",
            entityName: "RecoveryCase",
            entityId: recoveryCase.Id,
            description:
                $"Recovery case created for student {recoveryCase.StudentId}");
    }

    public async Task UpdateStatusAsync(
        long id,
        UpdateRecoveryStatusRequest request)
    {
        var recoveryCase =
            await _repository
                .GetByIdAsync(
                    id,
                    _currentUserService.TenantId);

        if (recoveryCase == null)
        {
            throw new Exception(
                "Recovery case not found.");
        }

        recoveryCase.Status =
            request.Status;

        recoveryCase.Notes =
            request.Notes;

        recoveryCase.PromiseToPayDate =
            request.PromiseToPayDate;

        await _repository.SaveChangesAsync();

        await _auditLogService.LogAsync(
            moduleName: "Recovery",
            actionName: "StatusChange",
            entityName: "RecoveryCase",
            entityId: recoveryCase.Id,
            description:
                $"Recovery case status changed to {request.Status}");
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

    public async Task<List<RecoveryCase>>
        GetAllAsync()
    {
        return await _repository
            .GetAllAsync(
                _currentUserService.TenantId);
    }

    public async Task<RecoveryDashboardDto>
        GetDashboardAsync()
    {
        var cases =
            await _repository
                .GetAllAsync(
                    _currentUserService.TenantId);

        var totalCases =
            cases.Count;

        var pendingCases =
            cases.Count(x =>
                x.Status == "Pending");

        var contactedCases =
            cases.Count(x =>
                x.Status == "Contacted");

        var promiseToPayCases =
            cases.Count(x =>
                x.Status == "PromiseToPay");

        var recoveredCases =
            cases.Count(x =>
                x.Status == "Recovered");

        decimal recoveryRate = 0;

        if (totalCases > 0)
        {
            recoveryRate =
                Math.Round(
                    ((decimal)recoveredCases
                     / totalCases) * 100,
                    2);
        }

        return new RecoveryDashboardDto
        {
            TotalCases = totalCases,
            PendingCases = pendingCases,
            ContactedCases = contactedCases,
            PromiseToPayCases =
                promiseToPayCases,
            RecoveredCases =
                recoveredCases,
            RecoverySuccessRate =
                recoveryRate
        };
    }
}