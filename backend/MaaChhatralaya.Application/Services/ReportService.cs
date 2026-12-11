using MaaChhatralaya.Application.DTOs.Reports;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Application.Common;

namespace MaaChhatralaya.Application.Services;

public sealed class ReportService : IReportService
{
    private readonly IReportRepository _reportRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IBranchRepository _branchRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly IBedRepository _bedRepository;
    
    private readonly IStudentRepository
    _studentRepository;

    private readonly IFeeTransactionRepository
    _feeTransactionRepository;

    private readonly IStudentFeeAssignmentRepository
    _studentFeeAssignmentRepository;


    public ReportService(
    IReportRepository reportRepository,
    ICurrentUserService currentUserService,
    IBranchRepository branchRepository,
    IRoomRepository roomRepository,
    IBedRepository bedRepository,
    IStudentRepository studentRepository,
    IFeeTransactionRepository feeTransactionRepository,
    IStudentFeeAssignmentRepository studentFeeAssignmentRepository)
{
    _reportRepository = reportRepository;
    _currentUserService = currentUserService;

    _branchRepository = branchRepository;
    _roomRepository = roomRepository;
    _bedRepository = bedRepository;

    _studentRepository = studentRepository;
    _feeTransactionRepository = feeTransactionRepository;
    _studentFeeAssignmentRepository =
        studentFeeAssignmentRepository;
}

    public async Task<List<StudentReportDto>>
    GetStudentReportAsync()
{
    var tenantId =
        _currentUserService.TenantId;

    var students =
        await _reportRepository
            .GetStudentsForReportAsync(
                tenantId);

    var report = new List<StudentReportDto>();

    foreach (var student in students)
    {
        var branch =
            await _branchRepository.GetByIdAsync(
                student.BranchId,
                tenantId);

        var room =
            await _roomRepository.GetByIdAsync(
                student.RoomId,
                tenantId);

        var bed =
            await _bedRepository.GetByIdAsync(
                student.BedId,
                tenantId);

        report.Add(
            new StudentReportDto
            {
                StudentId = student.StudentId,
                FullName = student.FullName,

                BranchName =
                    branch?.BranchName ?? string.Empty,

                HostelName = string.Empty,

                WingName = string.Empty,

                FloorName = string.Empty,

                RoomNumber =
                    room?.RoomNumber ?? string.Empty,

                BedNumber =
                    bed?.BedNumber ?? string.Empty
            });
    }

    return report;
}

public async Task<OccupancyReportDto>
    GetOccupancyReportAsync()
{
    var tenantId =
        _currentUserService.TenantId;

    var totalBeds =
        await _reportRepository
            .GetTotalBedsAsync(
                tenantId);

    var occupiedBeds =
        await _reportRepository
            .GetOccupiedBedsAsync(
                tenantId);

    var vacantBeds =
        totalBeds - occupiedBeds;

    decimal percentage = 0;

    if (totalBeds > 0)
    {
        percentage =
            (decimal)occupiedBeds * 100
            / totalBeds;
    }

    return new OccupancyReportDto
    {
        TotalBeds = totalBeds,
        OccupiedBeds = occupiedBeds,
        VacantBeds = vacantBeds,
        OccupancyPercentage =
            Math.Round(
                percentage,
                2)
    };
}

public async Task<FeeCollectionReportDto>
    GetFeeCollectionReportAsync()
{
    var tenantId =
        _currentUserService.TenantId;

    var totalCollected =
        await _reportRepository
            .GetTotalFeeCollectedAsync(
                tenantId);

    var transactionCount =
        await _reportRepository
            .GetFeeTransactionCountAsync(
                tenantId);

    decimal averageTransaction = 0;

    if (transactionCount > 0)
    {
        averageTransaction =
            totalCollected / transactionCount;
    }

    return new FeeCollectionReportDto
    {
        TotalCollected = totalCollected,
        TransactionCount = transactionCount,
        AverageTransaction =
            Math.Round(
                averageTransaction,
                2)
    };
}

public async Task<ComplaintSummaryReportDto>
    GetComplaintSummaryReportAsync()
{
    var tenantId =
        _currentUserService.TenantId;

    var totalComplaints =
        await _reportRepository
            .GetTotalComplaintsAsync(
                tenantId);

    var openComplaints =
        await _reportRepository
            .GetOpenComplaintsAsync(
                tenantId);

    var resolvedComplaints =
        await _reportRepository
            .GetResolvedComplaintsAsync(
                tenantId);

    return new ComplaintSummaryReportDto
    {
        TotalComplaints = totalComplaints,
        OpenComplaints = openComplaints,
        ResolvedComplaints = resolvedComplaints
    };
}

public async Task<AttendanceReportDto>
    GetAttendanceReportAsync()
{
    var tenantId =
        _currentUserService.TenantId;

    var totalStudents =
        await _reportRepository
            .GetTotalStudentsAsync(
                tenantId);

    var presentToday =
        await _reportRepository
            .GetPresentTodayAsync(
                tenantId);

    var absentToday =
        totalStudents - presentToday;

    decimal percentage = 0;

    if (totalStudents > 0)
    {
        percentage =
            ((decimal)presentToday * 100)
            / totalStudents;
    }

    return new AttendanceReportDto
    {
        TotalStudents = totalStudents,
        PresentToday = presentToday,
        AbsentToday = absentToday,
        AttendancePercentage =
            Math.Round(
                percentage,
                2)
    };
}

public async Task<List<FeeDefaulterReportDto>>
    GetFeeDefaultersReportAsync()
{
    var tenantId =
        _currentUserService.TenantId;

    var assignments =
        await _studentFeeAssignmentRepository
            .GetAllActiveAsync(
                tenantId);

    var report =
        new List<FeeDefaulterReportDto>();

    foreach (var assignment in assignments)
    {
        var student =
            await _studentRepository
                .GetByIdAsync(
                    assignment.StudentId,
                    tenantId);

        if (student == null)
        {
            continue;
        }

        var transactions =
            await _feeTransactionRepository
                .GetByStudentIdAsync(
                    student.StudentId,
                    tenantId);

        var paidAmount =
            transactions.Sum(x => x.Amount);

        var pendingAmount =
            assignment.AssignedAmount -
            paidAmount;

        if (pendingAmount <= 0)
        {
            continue;
        }

        report.Add(
            new FeeDefaulterReportDto
            {
                StudentId =
                    student.StudentId,

                StudentName =
                    student.FullName,

                AssignedAmount =
                    assignment.AssignedAmount,

                PaidAmount =
                    paidAmount,

                PendingAmount =
                    pendingAmount
            });
    }

    return report;
}



}