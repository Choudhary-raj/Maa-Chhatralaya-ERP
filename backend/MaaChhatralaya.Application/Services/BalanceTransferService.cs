using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.BalanceTransfer;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class BalanceTransferService : IBalanceTransferService
{
    private readonly IBalanceTransferRepository _repository;
    private readonly IStudentRepository _students;
    private readonly IBranchRepository _branches;
    private readonly IStudentFeeAssignmentRepository _assignments;
    private readonly IFeeTransactionRepository _transactions;
    private readonly IFeeBalanceService _balances;
    private readonly IRolePermissionRepository _permissions;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditLogService _audit;
    private readonly IUnitOfWork _unitOfWork;

    public BalanceTransferService(
        IBalanceTransferRepository repository,
        IStudentRepository students,
        IBranchRepository branches,
        IStudentFeeAssignmentRepository assignments,
        IFeeTransactionRepository transactions,
        IFeeBalanceService balances,
        IRolePermissionRepository permissions,
        ICurrentUserService currentUser,
        IAuditLogService audit,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _students = students;
        _branches = branches;
        _assignments = assignments;
        _transactions = transactions;
        _balances = balances;
        _permissions = permissions;
        _currentUser = currentUser;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<BalanceTransferPreview> PreviewAsync(long studentId, long sourceBranchId, long destinationBranchId)
    {
        ValidateIds(studentId, sourceBranchId, destinationBranchId);
        BalanceTransferPreview? preview = null;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await RequirePermissionAsync();
            await LockStudentAsync(studentId);
            await RequirePermissionAsync();
            preview = await CreatePreviewAsync(studentId, sourceBranchId, destinationBranchId);
        });
        return preview ?? throw new InvalidOperationException("Balance transfer preview did not complete.");
    }

    public async Task<BalanceTransferResponse> ExecuteAsync(long studentId, BalanceTransferRequest request)
    {
        ValidateIds(studentId, request.SourceBranchId, request.DestinationBranchId);
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey) || request.IdempotencyKey.Length > 128 ||
            string.IsNullOrEmpty(request.SnapshotToken) || request.SnapshotToken.Length != 64 ||
            request.SnapshotToken.Any(c => !Uri.IsHexDigit(c) || char.IsUpper(c)))
        {
            throw new BusinessRuleException("A valid idempotency key and preview token are required.");
        }

        var tenantId = _currentUser.TenantId;
        BalanceTransferResponse? response = null;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await RequirePermissionAsync();
            await _repository.LockIdempotencyKeyAsync(tenantId, request.IdempotencyKey);
            var existing = await _repository.GetByKeyAsync(tenantId, request.IdempotencyKey);
            if (existing is not null)
            {
                if (existing.StudentId != studentId ||
                    existing.SourceBranchId != request.SourceBranchId ||
                    existing.DestinationBranchId != request.DestinationBranchId ||
                    existing.ApprovedByUserId != _currentUser.UserId ||
                    existing.SnapshotToken != request.SnapshotToken)
                {
                    throw new BusinessRuleException("The idempotency key was already used for a different request.");
                }
                response = ToResponse(existing, await _repository.GetLinesAsync(tenantId, existing.Id));
                return;
            }

            await LockStudentAsync(studentId);
            await RequirePermissionAsync();
            var preview = await CreatePreviewAsync(studentId, request.SourceBranchId, request.DestinationBranchId);
            if (!preview.CanTransfer)
            {
                throw new BusinessRuleException(preview.BlockingReason!);
            }
            if (!string.Equals(preview.SnapshotToken, request.SnapshotToken, StringComparison.Ordinal))
            {
                throw new BusinessRuleException("The balance preview is stale. Request a new preview.");
            }

            var transfer = new BalanceTransfer
            {
                TenantId = tenantId,
                StudentId = studentId,
                SourceBranchId = request.SourceBranchId,
                DestinationBranchId = request.DestinationBranchId,
                ApprovedByUserId = _currentUser.UserId,
                ApprovedAt = DateTime.UtcNow,
                IdempotencyKey = request.IdempotencyKey,
                SnapshotToken = request.SnapshotToken,
                TotalAmount = preview.OutstandingAmount
            };
            await _repository.AddAsync(transfer);
            await _repository.SaveChangesAsync();
            var lines = preview.Assignments.Select(item => new BalanceTransferLine
            {
                TenantId = tenantId,
                BalanceTransferId = transfer.Id,
                StudentFeeAssignmentId = item.AssignmentId,
                Amount = item.OutstandingAmount
            }).ToList();
            await _repository.AddLinesAsync(lines);
            await _repository.SaveChangesAsync();
            await _audit.LogAsync("Finance", "BalanceTransfer", "BalanceTransfer", transfer.Id,
                $"Student {studentId} balance {transfer.TotalAmount.ToString(CultureInfo.InvariantCulture)} " +
                $"transferred from branch {transfer.SourceBranchId} to branch {transfer.DestinationBranchId}.");
            response = ToResponse(transfer, lines);
        });
        return response ?? throw new InvalidOperationException("Balance transfer did not complete.");
    }

    private async Task<BalanceTransferPreview> CreatePreviewAsync(long studentId, long sourceBranchId, long destinationBranchId)
    {
        var tenantId = _currentUser.TenantId;
        _ = await _branches.GetByIdAsync(sourceBranchId, tenantId)
            ?? throw new NotFoundException("Source branch not found.");
        var destination = await _branches.GetByIdAsync(destinationBranchId, tenantId)
            ?? throw new NotFoundException("Destination branch not found.");
        if (!destination.IsActive)
        {
            throw new BusinessRuleException("The destination branch must be active.");
        }

        var balance = (await _balances.GetBalancesAsync(tenantId, studentId)).SingleOrDefault()
            ?? new StudentFeeBalance { StudentId = studentId };
        var assignments = await _assignments.GetPayableByStudentOrderedAsync(studentId, tenantId);
        var amounts = await _transactions.GetAllocatedAmountsByStudentAsync(studentId, tenantId);
        var owners = await _repository.GetOriginalOwnersAsync(tenantId, studentId);
        FinancialOwnership.ApplyHistory(owners, await _repository.GetOwnershipChangesAsync(tenantId, studentId));

        var preview = new BalanceTransferPreview
        {
            StudentId = studentId,
            SourceBranchId = sourceBranchId,
            DestinationBranchId = destinationBranchId,
            UnknownLegacyAmount = balance.UnknownLegacyAmount,
            UnknownAssignmentCount = balance.UnknownAssignmentCount,
            LegacyPaymentAmount = balance.LegacyPaymentAmount,
            UnallocatedCredit = balance.UnallocatedCredit
        };
        foreach (var assignment in assignments)
        {
            amounts.TryGetValue(assignment.Id, out var allocated);
            var outstanding = _balances.CalculateOutstanding(assignment.AssignedAmount, allocated);
            if (outstanding == 0)
            {
                continue;
            }
            preview.Assignments.Add(new BalanceTransferItem
            {
                AssignmentId = assignment.Id,
                OwnerBranchId = owners.TryGetValue(assignment.Id, out var owner) ? owner : null,
                OutstandingAmount = outstanding
            });
        }

        preview.OutstandingAmount = preview.Assignments.Sum(item => item.OutstandingAmount);
        if (preview.OutstandingAmount != balance.OutstandingAmount)
        {
            throw new BusinessRuleException("The student balance is inconsistent.");
        }
        preview.UnattributedAmount = preview.Assignments.Where(item => item.OwnerBranchId is null)
            .Sum(item => item.OutstandingAmount);
        var distinctOwners = preview.Assignments.Where(item => item.OwnerBranchId.HasValue)
            .Select(item => item.OwnerBranchId!.Value).Distinct().ToList();
        preview.BlockingReason = preview.OutstandingAmount <= 0 ? "There is no outstanding balance to transfer."
            : preview.UnattributedAmount > 0 ? "Unattributed payable balances cannot be transferred."
            : distinctOwners.Count > 1 ? "Mixed ownership balances cannot be transferred."
            : distinctOwners[0] != sourceBranchId ? "The source branch does not own the outstanding balance."
            : null;
        preview.CanTransfer = preview.BlockingReason is null;
        preview.SnapshotToken = ComputeSnapshot(preview);
        return preview;
    }

    private async Task RequirePermissionAsync()
    {
        if (_currentUser.UserId <= 0 || _currentUser.TenantId <= 0 || _currentUser.RoleId <= 0 ||
            !await _permissions.IsGrantedAsync(_currentUser.UserId, _currentUser.TenantId,
                _currentUser.RoleId, PermissionCodes.TransferBalance))
        {
            throw new ForbiddenException("The balance-transfer permission is required.");
        }
    }

    private async Task LockStudentAsync(long studentId)
    {
        _ = await _students.GetByIdForUpdateAsync(studentId, _currentUser.TenantId)
            ?? throw new NotFoundException("Student not found.");
    }

    private static void ValidateIds(long studentId, long sourceBranchId, long destinationBranchId)
    {
        if (studentId <= 0 || sourceBranchId <= 0 || destinationBranchId <= 0 ||
            sourceBranchId == destinationBranchId)
        {
            throw new BusinessRuleException("A student and distinct valid branches are required.");
        }
    }

    private static string ComputeSnapshot(BalanceTransferPreview preview)
    {
        var content = new StringBuilder();
        content.Append(CultureInfo.InvariantCulture,
            $"{preview.StudentId}|{preview.SourceBranchId}|{preview.DestinationBranchId}|{preview.UnknownLegacyAmount:G29}|{preview.UnknownAssignmentCount}|{preview.LegacyPaymentAmount:G29}|{preview.UnallocatedCredit:G29}");
        foreach (var item in preview.Assignments)
        {
            content.Append(CultureInfo.InvariantCulture,
                $"|{item.AssignmentId}:{item.OwnerBranchId?.ToString(CultureInfo.InvariantCulture) ?? "none"}:{item.OutstandingAmount:G29}");
        }
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content.ToString())));
    }

    private static BalanceTransferResponse ToResponse(BalanceTransfer transfer, IEnumerable<BalanceTransferLine> lines) =>
        new()
        {
            TransferId = transfer.Id,
            StudentId = transfer.StudentId,
            SourceBranchId = transfer.SourceBranchId,
            DestinationBranchId = transfer.DestinationBranchId,
            TotalAmount = transfer.TotalAmount,
            ApprovedByUserId = transfer.ApprovedByUserId,
            ApprovedAt = transfer.ApprovedAt,
            Assignments = lines.Select(line => new BalanceTransferItem
            {
                AssignmentId = line.StudentFeeAssignmentId,
                OwnerBranchId = transfer.DestinationBranchId,
                OutstandingAmount = line.Amount
            }).ToList()
        };
}
