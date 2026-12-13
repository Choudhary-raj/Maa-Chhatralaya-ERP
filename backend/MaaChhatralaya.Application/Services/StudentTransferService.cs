using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Students;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class StudentTransferService : IStudentTransferService
{
    private readonly IStudentRepository _studentRepository;
    private readonly IBedAllocationRepository _allocationRepository;
    private readonly IBedRepository _bedRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditLogService _auditLogService;
    private readonly IUnitOfWork _unitOfWork;

    public StudentTransferService(
        IStudentRepository studentRepository,
        IBedAllocationRepository allocationRepository,
        IBedRepository bedRepository,
        IRoomRepository roomRepository,
        IBranchRepository branchRepository,
        ICurrentUserService currentUserService,
        IAuditLogService auditLogService,
        IUnitOfWork unitOfWork)
    {
        _studentRepository = studentRepository;
        _allocationRepository = allocationRepository;
        _bedRepository = bedRepository;
        _roomRepository = roomRepository;
        _branchRepository = branchRepository;
        _currentUserService = currentUserService;
        _auditLogService = auditLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<StudentTransferResponse> TransferAsync(long studentId, long destinationBedId)
    {
        var tenantId = _currentUserService.TenantId;
        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        if (studentId <= 0 || destinationBedId <= 0)
        {
            throw new BusinessRuleException(
                "A valid student and destination bed are required.");
        }

        StudentTransferResponse? response = null;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var student = await _studentRepository.GetByIdForUpdateAsync(
                studentId, tenantId)
                ?? throw new NotFoundException("Student not found.");
            if (!student.IsActive)
            {
                throw new BusinessRuleException("Student is inactive.");
            }

            var sourceAllocation = await _allocationRepository.GetActiveByStudentIdAsync(
                studentId, tenantId)
                ?? throw new NotFoundException("No active allocation found.");
            var sourceBedId = sourceAllocation.BedId;
            if (sourceBedId == destinationBedId)
            {
                throw new BusinessRuleException(
                    "Destination bed is already the student's current bed.");
            }

            // Every transfer locks both beds in the same order.
            var firstBed = await _bedRepository.GetByIdForUpdateAsync(
                Math.Min(sourceBedId, destinationBedId), tenantId)
                ?? throw new NotFoundException("Bed not found.");
            var secondBed = await _bedRepository.GetByIdForUpdateAsync(
                Math.Max(sourceBedId, destinationBedId), tenantId)
                ?? throw new NotFoundException("Bed not found.");
            var sourceBed = firstBed.BedId == sourceBedId ? firstBed : secondBed;
            var destinationBed = firstBed.BedId == destinationBedId ? firstBed : secondBed;

            sourceAllocation = await _allocationRepository.GetActiveForUpdateAsync(
                sourceAllocation.AllocationId, studentId, tenantId)
                ?? throw new NotFoundException("No active allocation found.");
            if (sourceAllocation.BedId != sourceBedId ||
                sourceAllocation.ReleasedDate is not null ||
                student.BedId != sourceBedId ||
                !sourceBed.IsOccupied ||
                await _allocationRepository.HasOtherActiveByStudentIdAsync(
                    studentId, sourceAllocation.AllocationId, tenantId) ||
                await _allocationRepository.HasOtherActiveByBedIdAsync(
                    sourceBedId, sourceAllocation.AllocationId, tenantId))
            {
                throw new BusinessRuleException(
                    "The student's current allocation is inconsistent.");
            }

            var sourceRoom = await _roomRepository.GetByIdAsync(
                sourceBed.RoomId, tenantId)
                ?? throw new NotFoundException("Room not found.");
            if (sourceRoom.RoomId != student.RoomId ||
                sourceRoom.BranchId != student.BranchId)
            {
                throw new BusinessRuleException(
                    "The student's current branch, room and bed are inconsistent.");
            }

            if (await _branchRepository.GetByIdAsync(student.BranchId, tenantId) is null)
            {
                throw new NotFoundException("Branch not found.");
            }

            var destinationRoom = await _roomRepository.GetByIdAsync(
                destinationBed.RoomId, tenantId)
                ?? throw new NotFoundException("Room not found.");
            var destinationBranch = await _branchRepository.GetByIdAsync(
                destinationRoom.BranchId, tenantId)
                ?? throw new NotFoundException("Branch not found.");
            if (!destinationBed.IsActive ||
                !destinationRoom.IsActive ||
                !destinationBranch.IsActive)
            {
                throw new BusinessRuleException(
                    "Destination branch, room and bed must be active.");
            }

            if (destinationBed.IsOccupied ||
                await _allocationRepository.GetActiveByBedIdAsync(
                    destinationBedId, tenantId) is not null)
            {
                throw new BusinessRuleException("Destination bed is already occupied.");
            }

            var transferredAt = DateTime.UtcNow;
            sourceAllocation.IsActive = false;
            sourceAllocation.ReleasedDate = transferredAt;
            if (!await _allocationRepository.UpdateAsync(sourceAllocation, tenantId))
            {
                throw new NotFoundException("Bed allocation not found.");
            }

            await _allocationRepository.AddAsync(new BedAllocation
            {
                TenantId = tenantId,
                StudentId = studentId,
                BedId = destinationBedId,
                AllocatedDate = transferredAt,
                CreatedAt = transferredAt,
                IsActive = true
            });

            if (!await _bedRepository.UpdateOccupancyAsync(sourceBedId, tenantId, false) ||
                !await _bedRepository.UpdateOccupancyAsync(destinationBedId, tenantId, true))
            {
                throw new NotFoundException("Bed not found.");
            }

            response = new StudentTransferResponse
            {
                StudentCode = student.StudentCode,
                OldBranchId = student.BranchId,
                OldRoomId = student.RoomId,
                OldBedId = student.BedId,
                NewBranchId = destinationBranch.BranchId,
                NewRoomId = destinationRoom.RoomId,
                NewBedId = destinationBedId
            };
            student.BranchId = destinationBranch.BranchId;
            student.RoomId = destinationRoom.RoomId;
            student.BedId = destinationBedId;
            await _studentRepository.UpdateAsync(student);

            await _auditLogService.LogAsync(
                "Student",
                "Transfer",
                "Student",
                studentId,
                $"Student transferred from branch {response.OldBranchId}, bed {sourceBedId} " +
                $"to branch {destinationBranch.BranchId}, bed {destinationBedId}.");
        });

        return response
            ?? throw new InvalidOperationException("Student transfer did not complete.");
    }
}
