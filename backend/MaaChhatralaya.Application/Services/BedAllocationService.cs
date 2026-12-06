using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class BedAllocationService : IBedAllocationService
{
    private readonly IBedAllocationRepository _allocationRepository;
    private readonly IBedRepository _bedRepository;
    private readonly IStudentRepository _studentRepository;

    public BedAllocationService(
        IBedAllocationRepository allocationRepository,
        IBedRepository bedRepository,
        IStudentRepository studentRepository)
    {
        _allocationRepository = allocationRepository;
        _bedRepository = bedRepository;
        _studentRepository = studentRepository;
    }

    public async Task AllocateBedAsync(
        long tenantId,
        long studentId,
        long bedId)
    {
        var student =
            await _studentRepository.GetByIdAsync(
                studentId,
                tenantId);

        if (student is null)
        {
            throw new Exception(
                "Student not found.");
        }

        var bed =
            await _bedRepository.GetByIdAsync(
                bedId,
                tenantId);

        if (bed is null)
        {
            throw new Exception(
                "Bed not found.");
        }

        if (bed.IsOccupied)
        {
            throw new Exception(
                "Bed is already occupied.");
        }

        var activeAllocation =
            await _allocationRepository
                .GetActiveByStudentIdAsync(
                    studentId);

        if (activeAllocation is not null)
        {
            throw new Exception(
                "Student already has an active bed.");
        }

        var allocation = new BedAllocation
        {
            StudentId = studentId,
            BedId = bedId,
            AllocationDate = DateTime.UtcNow,
            IsActive = true
        };

        await _allocationRepository
            .AddAsync(allocation);

        bed.IsOccupied = true;

        await _bedRepository
            .UpdateAsync(bed);

        await _bedRepository
            .SaveChangesAsync();
    }
    public async Task CheckoutAsync(
    long tenantId,
    long studentId)
{
    var student =
        await _studentRepository.GetByIdAsync(
            studentId,
            tenantId);

    if (student is null)
    {
        throw new Exception(
            "Student not found.");
    }

    var allocation =
        await _allocationRepository
            .GetActiveByStudentIdAsync(
                studentId);

    if (allocation is null)
    {
        throw new Exception(
            "No active allocation found.");
    }

    var bed =
        await _bedRepository.GetByIdAsync(
            allocation.BedId,
            tenantId);

    if (bed is null)
    {
        throw new Exception(
            "Bed not found.");
    }

    allocation.CheckoutDate =
        DateTime.UtcNow;

    allocation.IsActive = false;

    await _allocationRepository
        .UpdateAsync(allocation);

    bed.IsOccupied = false;

    await _bedRepository
        .UpdateAsync(bed);

    await _bedRepository
        .SaveChangesAsync();
}
}