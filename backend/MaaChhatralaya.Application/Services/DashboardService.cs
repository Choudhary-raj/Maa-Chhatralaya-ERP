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
    private readonly IFeeBalanceService _balanceService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IHostelCalendar _calendar;

    public DashboardService(
        IDashboardRepository repository,
        ICurrentUserService currentUserService,
        IFeeBalanceService balanceService,
        IUnitOfWork unitOfWork,
        IHostelCalendar calendar)
    {
        _calendar = calendar;
        _repository = repository;
        _currentUserService = currentUserService;
        _balanceService = balanceService;
        _unitOfWork = unitOfWork;
    }

    public async Task<DashboardSummaryDto>
    GetSummaryAsync()
    {
        DashboardSummaryDto? result = null;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
            result = await GetSummaryCoreAsync(), System.Data.IsolationLevel.RepeatableRead);
        return result ?? throw new InvalidOperationException("The dashboard summary did not complete.");
    }

    private async Task<DashboardSummaryDto> GetSummaryCoreAsync()
{
    var tenantId = GetTenantId();
    var balances = await _balanceService.GetBalancesAsync(tenantId);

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
    await _calendar
            .CountPresentTodayAsync(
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

        TotalCollection = balances.Sum(item => item.TotalPayments),
        LegacyPaymentAmount = balances.Sum(item => item.LegacyPaymentAmount),
        UnallocatedCredit = balances.Sum(item => item.UnallocatedCredit),
        UnknownLegacyAmount = balances.Sum(item => item.UnknownLegacyAmount),
        UnknownAssignmentCount = balances.Sum(item => item.UnknownAssignmentCount),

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
                tenantId),

        PresentToday = presentToday,
        AbsentToday = absentToday,
        AttendancePercentage = attendancePercentage
    };
}

public async Task<OutstandingFeeDashboardDto>
    GetOutstandingFeeDashboardAsync()
{
var tenantId = GetTenantId();

    var balances = await _balanceService.GetBalancesAsync(tenantId);
    var assigned = balances.Sum(item => item.AssignedAmount);
    var collected = balances.Sum(item => item.TotalPayments);
    var allocated = balances.Sum(item => item.AllocatedAmount);

    decimal recovery = 0;

    if (assigned > 0)
    {
        recovery =
            Math.Round(
                (allocated * 100) / assigned,
                2);
    }

    return new OutstandingFeeDashboardDto
    {
        TotalAssignedAmount =
            assigned,

        TotalCollectedAmount =
            collected,

        TotalOutstandingAmount =
            balances.Sum(item => item.OutstandingAmount),

        TotalDefaulters =
            balances.Count(item => item.OutstandingAmount > 0),

        RecoveryPercentage =
            recovery,
        AllocatedAmount = allocated,
        UnknownLegacyAmount = balances.Sum(item => item.UnknownLegacyAmount),
        UnknownAssignmentCount = balances.Sum(item => item.UnknownAssignmentCount),
        UnallocatedCredit = balances.Sum(item => item.UnallocatedCredit),
        LegacyPaymentAmount = balances.Sum(item => item.LegacyPaymentAmount)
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