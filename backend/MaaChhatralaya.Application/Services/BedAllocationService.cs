using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Students;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class BedAllocationService : IBedAllocationService
{
    private readonly IBedAllocationRepository _allocationRepository;
    private readonly IBedRepository _bedRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditLogService _auditLogService;
    private readonly IUnitOfWork _unitOfWork;

    public BedAllocationService(
        IBedAllocationRepository allocationRepository,
        IBedRepository bedRepository,
        IRoomRepository roomRepository,
        IStudentRepository studentRepository,
        ICurrentUserService currentUserService,
        IAuditLogService auditLogService,
        IUnitOfWork unitOfWork)
    {
        _allocationRepository = allocationRepository;
        _bedRepository = bedRepository;
        _roomRepository = roomRepository;
        _studentRepository = studentRepository;
        _currentUserService = currentUserService;
        _auditLogService = auditLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task AllocateBedAsync(
        long studentId,
        long bedId)
    {
        var tenantId = GetTenantId();

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var student =
                await _studentRepository.GetByIdForUpdateAsync(
                    studentId,
                    tenantId);

            if (student is null)
            {
                throw new NotFoundException(
                    "Student not found.");
            }

            if (!student.IsActive)
            {
                throw new BusinessRuleException("Student is inactive.");
            }

            var bed =
                await _bedRepository.GetByIdForUpdateAsync(
                    bedId,
                    tenantId);

            if (bed is null)
            {
                throw new NotFoundException(
                    "Bed not found.");
            }

            if (bed.IsOccupied ||
                await _allocationRepository.GetActiveByBedIdAsync(bedId, tenantId) is not null)
            {
                throw new BusinessRuleException(
                    "Bed is already occupied.");
            }

            // An inactive bed, or one in an inactive room, cannot take a new allocation. The bed row
            // is locked, so this cannot race with its own deactivation.
            var room = await _roomRepository.GetByIdAsync(bed.RoomId, tenantId);
            if (!bed.IsActive || room is not { IsActive: true })
            {
                throw new BusinessRuleException(
                    "Bed and room must be active to allocate.");
            }

            var activeAllocation =
                await _allocationRepository
                    .GetActiveByStudentIdAsync(
                        studentId,
                        tenantId);

            if (activeAllocation is not null)
            {
                throw new BusinessRuleException(
                    "Student already has an active bed.");
            }

            var allocation = new BedAllocation
            {
                TenantId = tenantId,
                StudentId = studentId,
                BedId = bedId,
                AllocatedDate = DateTime.UtcNow,
                IsActive = true
            };

            await _allocationRepository.AddAsync(allocation);

            if (!await _bedRepository.UpdateOccupancyAsync(
                    bedId,
                    tenantId,
                    true))
            {
                throw new NotFoundException(
                    "Bed not found.");
            }

            await _bedRepository.SaveChangesAsync();

            await _auditLogService.LogAsync(
                "BedAllocation",
                "Allocate",
                "BedAllocation",
                allocation.AllocationId,
                $"Bed {bedId} allocated to student {studentId}.");
        });
    }

    public async Task CheckoutAsync(
        long studentId)
    {
        var tenantId = GetTenantId();

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var student =
                await _studentRepository.GetByIdForUpdateAsync(
                    studentId,
                    tenantId);

            if (student is null)
            {
                throw new NotFoundException(
                    "Student not found.");
            }

            var allocation =
                await _allocationRepository
                    .GetActiveByStudentIdAsync(
                        studentId,
                        tenantId);

            if (allocation is null)
            {
                throw new NotFoundException(
                    "No active allocation found.");
            }

            var bedId = allocation.BedId;
            var bed =
                await _bedRepository.GetByIdForUpdateAsync(
                    bedId,
                    tenantId);

            if (bed is null)
            {
                throw new NotFoundException(
                    "Bed not found.");
            }

            allocation = await _allocationRepository.GetActiveForUpdateAsync(
                allocation.AllocationId,
                studentId,
                tenantId);

            if (allocation is null)
            {
                throw new NotFoundException(
                    "No active allocation found.");
            }

            if (allocation.BedId != bedId)
            {
                throw new BusinessRuleException(
                    "Bed allocation changed during checkout.");
            }

            if (await _allocationRepository.HasOtherActiveByBedIdAsync(
                    bedId, allocation.AllocationId, tenantId))
            {
                throw new BusinessRuleException(
                    "Bed has multiple active allocations.");
            }

            allocation.ReleasedDate = DateTime.UtcNow;
            allocation.IsActive = false;

            if (!await _allocationRepository.UpdateAsync(
                    allocation,
                    tenantId))
            {
                throw new NotFoundException(
                    "Bed allocation not found.");
            }

            if (!await _bedRepository.UpdateOccupancyAsync(
                    bedId,
                    tenantId,
                    false))
            {
                throw new NotFoundException(
                    "Bed not found.");
            }

            await _bedRepository.SaveChangesAsync();

            await _auditLogService.LogAsync(
                "BedAllocation",
                "Checkout",
                "BedAllocation",
                allocation.AllocationId,
                $"Bed {bedId} checked out for student {studentId}.");
        });
    }

    public async Task<StudentAllocationHistoryResponse> GetHistoryAsync(long studentId)
    {
        var tenantId = GetTenantId();
        var student = await _studentRepository.GetByIdAsync(studentId, tenantId)
            ?? throw new NotFoundException("Student not found.");
        var history = await _allocationRepository.GetHistoryByStudentIdAsync(studentId, tenantId);

        return new StudentAllocationHistoryResponse
        {
            StudentCode = student.StudentCode,
            Allocations = history.Select(row => new StudentAllocationHistoryEntry
            {
                AllocationId = row.Allocation.AllocationId,
                BedId = row.Allocation.BedId,
                BedNumber = row.Bed?.BedNumber,
                RoomId = row.Room?.RoomId,
                RoomNumber = row.Room?.RoomNumber,
                BranchId = row.Branch?.BranchId,
                BranchName = row.Branch?.BranchName,
                AllocatedDate = row.Allocation.AllocatedDate,
                ReleasedDate = row.Allocation.ReleasedDate,
                IsActive = row.Allocation.IsActive
            }).ToList()
        };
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