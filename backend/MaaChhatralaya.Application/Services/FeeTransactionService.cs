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
    private readonly IStudentFeeAssignmentRepository _assignmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFeeBalanceService _balanceService;

    public FeeTransactionService(
        IFeeTransactionRepository repository,
        IStudentRepository studentRepository,
        IAuditLogService auditLogService,
        INotificationService notificationService,
        ICurrentUserService currentUserService,
        IStudentFeeAssignmentRepository assignmentRepository,
        IUnitOfWork unitOfWork,
        IFeeBalanceService balanceService)
    {
        _repository = repository;
        _studentRepository = studentRepository;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
        _currentUserService = currentUserService;
        _assignmentRepository = assignmentRepository;
        _unitOfWork = unitOfWork;
        _balanceService = balanceService;
    }

    public async Task PayFeeAsync(
        long studentId,
        decimal amount,
        string paymentMode,
        string remarks)
    {
        var tenantId = GetTenantId();
        if (amount <= 0)
        {
            throw new BusinessRuleException("The payment amount must be positive.");
        }

        string? studentName = null;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var student = await _studentRepository.GetByIdForUpdateAsync(studentId, tenantId)
                ?? throw new NotFoundException("Student not found.");
            studentName = student.FullName;
            var now = DateTime.UtcNow;
            var transaction = new FeeTransaction
            {
                TenantId = tenantId,
                StudentId = studentId,
                Amount = amount,
                AllocationVersion = 1,
                PaymentDate = now,
                PaymentMode = paymentMode,
                Remarks = remarks,
                CreatedAt = now
            };

            var assignments = await _assignmentRepository.GetPayableByStudentOrderedAsync(
                studentId, tenantId);
            var allocatedAmounts = await _repository.GetAllocatedAmountsByStudentAsync(
                studentId, tenantId);
            await _repository.AddAsync(transaction);
            await _repository.SaveChangesAsync();

            var remaining = amount;
            var allocations = new List<PaymentAllocation>();
            foreach (var assignment in assignments)
            {
                allocatedAmounts.TryGetValue(assignment.Id, out var previouslyAllocated);
                var outstanding = _balanceService.CalculateOutstanding(
                    assignment.AssignedAmount, previouslyAllocated);
                if (outstanding == 0 || remaining == 0)
                {
                    continue;
                }

                var allocated = Math.Min(remaining, outstanding);
                allocations.Add(new PaymentAllocation
                {
                    TenantId = tenantId,
                    FeeTransactionId = transaction.Id,
                    StudentFeeAssignmentId = assignment.Id,
                    AllocatedAmount = allocated,
                    CreatedAt = now
                });
                remaining -= allocated;
            }

            await _repository.AddAllocationsAsync(allocations);
            await _repository.SaveChangesAsync();
            await _auditLogService.LogAsync(
                "Fee",
                "Collect",
                "FeeTransaction",
                transaction.Id,
                $"Fee collected: ₹{amount} from student '{student.FullName}'; allocated ₹{amount - remaining}, unallocated ₹{remaining}.");
        });

        await _notificationService.CreateForTenantAdminAsync(
            new Notification
            {
                Title = "Fee Received",
                Message =
                    $"Fee payment of ₹{amount} received from {studentName}."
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