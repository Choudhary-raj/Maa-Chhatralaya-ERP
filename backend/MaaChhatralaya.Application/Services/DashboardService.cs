using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Dashboard;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class DashboardService
    : IDashboardService
{
    private readonly IDashboardRepository _repository;
    private readonly ICurrentUserService _currentUserService;

    public DashboardService(
        IDashboardRepository repository,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _currentUserService = currentUserService;
    }

    public async Task<DashboardSummaryDto>
    GetSummaryAsync()
{
    var tenantId = GetTenantId();

    var totalBeds =
        await _repository.GetTotalBedsAsync(
            tenantId);

    var occupiedBeds =
        await _repository.GetOccupiedBedsAsync(
            tenantId);

    decimal occupancyPercentage = 0;

    if (totalBeds > 0)
    {
        occupancyPercentage =
            Math.Round(
                ((decimal)occupiedBeds / totalBeds) * 100,
                2);
    }

var presentToday =
    await _repository
        .GetPresentTodayCountAsync(
            tenantId);

var totalStudentsForAttendance =
    await _repository
        .GetTotalStudentsForAttendanceAsync(
            tenantId);

var absentToday =
    totalStudentsForAttendance -
    presentToday;

decimal attendancePercentage = 0;

if (totalStudentsForAttendance > 0)
{
    attendancePercentage =
        Math.Round(
            ((decimal)presentToday /
             totalStudentsForAttendance) * 100,
            2);
}
    return new DashboardSummaryDto
    {
        TotalStudents =
            await _repository.GetTotalStudentsAsync(
                tenantId),

        TotalBeds =
            totalBeds,

        OccupiedBeds =
            occupiedBeds,

        VacantBeds =
            await _repository.GetVacantBedsAsync(
                tenantId),

        OccupancyPercentage =
            occupancyPercentage,

        TotalCollection =
            await _repository.GetTotalCollectionAsync(
                tenantId),

        TransactionCount =
            await _repository.GetTransactionCountAsync(
                tenantId),

        TotalComplaints =
            await _repository.GetTotalComplaintsAsync(
                tenantId),

        OpenComplaints =
            await _repository.GetOpenComplaintsAsync(
                tenantId),

        VisitorsInsideCampus =
            await _repository.GetVisitorsInsideCampusAsync(
                tenantId)
    };
}

public async Task<OutstandingFeeDashboardDto>
    GetOutstandingFeeDashboardAsync()
{
var tenantId = GetTenantId();

    var assigned =
        await _repository
        .GetTotalAssignedAmountAsync(
            tenantId);

    var collected =
        await _repository
        .GetTotalCollectedAmountAsync(
            tenantId);

    var outstanding =
        assigned - collected;

    decimal recovery = 0;

    if (assigned > 0)
    {
        recovery =
            Math.Round(
                (collected * 100) / assigned,
                2);
    }

    return new OutstandingFeeDashboardDto
    {
        TotalAssignedAmount =
            assigned,

        TotalCollectedAmount =
            collected,

        TotalOutstandingAmount =
            outstanding,

        TotalDefaulters =
            await _repository
                .GetTotalDefaultersAsync(
                    tenantId),

        RecoveryPercentage =
            recovery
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