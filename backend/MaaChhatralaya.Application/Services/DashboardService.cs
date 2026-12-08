using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Dashboard;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class DashboardService
    : IDashboardService
{
    private readonly IDashboardRepository _repository;

    public DashboardService(
        IDashboardRepository repository)
    {
        _repository = repository;
    }

    public async Task<DashboardSummaryDto>
    GetSummaryAsync()
{
    var totalBeds =
        await _repository.GetTotalBedsAsync();

    var occupiedBeds =
        await _repository.GetOccupiedBedsAsync();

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
        .GetPresentTodayCountAsync();

var totalStudentsForAttendance =
    await _repository
        .GetTotalStudentsForAttendanceAsync();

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
            await _repository.GetTotalStudentsAsync(),

        TotalBeds =
            totalBeds,

        OccupiedBeds =
            occupiedBeds,

        VacantBeds =
            await _repository.GetVacantBedsAsync(),

        OccupancyPercentage =
            occupancyPercentage,

        TotalCollection =
            await _repository.GetTotalCollectionAsync(),

        TransactionCount =
            await _repository.GetTransactionCountAsync(),

        TotalComplaints =
            await _repository.GetTotalComplaintsAsync(),

        OpenComplaints =
            await _repository.GetOpenComplaintsAsync(),

        VisitorsInsideCampus =
            await _repository.GetVisitorsInsideCampusAsync()
    };
}

public async Task<OutstandingFeeDashboardDto>
    GetOutstandingFeeDashboardAsync()
{
    var assigned =
        await _repository
            .GetTotalAssignedAmountAsync();

    var collected =
        await _repository
            .GetTotalCollectedAmountAsync();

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
                .GetTotalDefaultersAsync(),

        RecoveryPercentage =
            recovery
    };
}



}