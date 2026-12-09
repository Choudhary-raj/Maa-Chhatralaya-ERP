using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class FeeTransactionService
    : IFeeTransactionService
{
    private readonly IFeeTransactionRepository _repository;
    private readonly IStudentRepository _studentRepository;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserService _currentUserService;

    public FeeTransactionService(
        IFeeTransactionRepository repository,
        IStudentRepository studentRepository,
        IAuditLogService auditLogService,
        INotificationService notificationService,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _studentRepository = studentRepository;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
        _currentUserService = currentUserService;
    }

    public async Task PayFeeAsync(
        long studentId,
        decimal amount,
        string paymentMode,
        string remarks)
    {
        var tenantId = GetTenantId();
        var student =
            await _studentRepository.GetByIdAsync(
                studentId,
                tenantId);

        if (student is null)
        {
            throw new NotFoundException(
                "Student not found.");
        }

        var transaction = new FeeTransaction
        {
            TenantId = tenantId,
            StudentId = studentId,
            Amount = amount,
            PaymentDate = DateTime.UtcNow,
            PaymentMode = paymentMode,
            Remarks = remarks,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(transaction);
        await _repository.SaveChangesAsync();

        await _auditLogService.LogAsync(
            "Fee",
            "Collect",
            "FeeTransaction",
            transaction.Id,
            $"Fee collected: ₹{amount} from student '{student.FullName}'.");

        await _notificationService.CreateAsync(
            new Notification
            {
                UserId = 1,
                Title = "Fee Received",
                Message =
                    $"Fee payment of ₹{amount} received from {student.FullName}."
            });
    }

    public async Task<List<FeeTransaction>> GetByStudentIdAsync(
        long studentId)
    {
        var tenantId = GetTenantId();
        var student =
            await _studentRepository.GetByIdAsync(
                studentId,
                tenantId);

        if (student is null)
        {
            throw new NotFoundException(
                "Student not found.");
        }

        return await _repository.GetByStudentIdAsync(
            studentId,
            tenantId);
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