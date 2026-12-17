using MaaChhatralaya.Application.DTOs.Reports;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;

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

    private readonly IFeeBalanceService _balanceService;
    private readonly IBalanceTransferRepository _transfers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IHostelCalendar _calendar;


    public ReportService(
    IReportRepository reportRepository,
    ICurrentUserService currentUserService,
    IBranchRepository branchRepository,
    IRoomRepository roomRepository,
    IBedRepository bedRepository,
    IStudentRepository studentRepository,
    IFeeBalanceService balanceService,
    IBalanceTransferRepository transfers,
    IUnitOfWork unitOfWork,
    IHostelCalendar calendar)
{
    _calendar = calendar;
    _reportRepository = reportRepository;
    _currentUserService = currentUserService;

    _branchRepository = branchRepository;
    _roomRepository = roomRepository;
    _bedRepository = bedRepository;

    _studentRepository = studentRepository;
    _balanceService = balanceService;
    _transfers = transfers;
    _unitOfWork = unitOfWork;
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

        var roomStructure =
            await _roomRepository.GetStructureByIdAsync(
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

                WingName = roomStructure?.WingName ?? string.Empty,

                FloorName = roomStructure?.FloorName ?? string.Empty,

                RoomNumber =
                    roomStructure?.Room.RoomNumber ?? string.Empty,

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
    var tenantId = _currentUserService.TenantId;
    FeeCollectionReportDto? result = null;
    await _unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        var balances = await _balanceService.GetBalancesAsync(tenantId);
        var totalCollected = balances.Sum(item => item.TotalPayments);
        var transactionCount = await _reportRepository.GetFeeTransactionCountAsync(tenantId);
        result = new FeeCollectionReportDto
        {
            TotalCollected = totalCollected,
            TransactionCount = transactionCount,
            AverageTransaction = transactionCount > 0 ? Math.Round(totalCollected / transactionCount, 2) : 0,
            LegacyPaymentAmount = balances.Sum(item => item.LegacyPaymentAmount),
            UnallocatedCredit = balances.Sum(item => item.UnallocatedCredit),
            UnknownLegacyAmount = balances.Sum(item => item.UnknownLegacyAmount),
            UnknownAssignmentCount = balances.Sum(item => item.UnknownAssignmentCount)
        };
    }, System.Data.IsolationLevel.RepeatableRead);
    return result ?? throw new InvalidOperationException("The fee collection report did not complete.");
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
        await _calendar
            .CountPresentTodayAsync(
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

    var balances = await _balanceService.GetBalancesAsync(tenantId);

    var report =
        new List<FeeDefaulterReportDto>();

    foreach (var balance in balances.Where(item => item.OutstandingAmount > 0))
    {
        var student =
            await _studentRepository
                .GetByIdAsync(
                    balance.StudentId,
                    tenantId);

        if (student == null)
        {
            throw new NotFoundException("Student for fee balance not found.");
        }

        report.Add(
            new FeeDefaulterReportDto
            {
                StudentId =
                    student.StudentId,

                StudentName =
                    student.FullName,

                AssignedAmount =
                    balance.AssignedAmount,

                PaidAmount =
                    balance.TotalPayments,

                PendingAmount =
                    balance.OutstandingAmount,
                AllocatedAmount = balance.AllocatedAmount,
                UnknownLegacyAmount = balance.UnknownLegacyAmount,
                UnknownAssignmentCount = balance.UnknownAssignmentCount,
                UnallocatedCredit = balance.UnallocatedCredit,
                LegacyPaymentAmount = balance.LegacyPaymentAmount
            });
    }

    return report;
}

public async Task<BranchOutstandingReportDto> GetBranchOutstandingAsync()
{
    var tenantId = _currentUserService.TenantId;
    BranchOutstandingReportDto? result = null;
    await _unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        var balances = await _balanceService.GetBalancesAsync(tenantId);
        var owners = await _transfers.GetOriginalOwnersAsync(tenantId);
        FinancialOwnership.ApplyHistory(owners, await _transfers.GetOwnershipChangesAsync(tenantId));
        var branchTotals = new Dictionary<long, decimal>();
        decimal unattributed = 0;
        foreach (var assignment in balances.SelectMany(balance => balance.PayableAssignments))
        {
            if (assignment.OutstandingAmount == 0)
            {
                continue;
            }
            if (owners.TryGetValue(assignment.AssignmentId, out var branchId))
            {
                branchTotals.TryGetValue(branchId, out var existing);
                branchTotals[branchId] = existing + assignment.OutstandingAmount;
            }
            else
            {
                unattributed += assignment.OutstandingAmount;
            }
        }
        result = new BranchOutstandingReportDto
        {
            TotalOutstandingAmount = balances.Sum(item => item.OutstandingAmount),
            UnattributedOutstandingAmount = unattributed,
            UnknownLegacyAmount = balances.Sum(item => item.UnknownLegacyAmount),
            UnknownAssignmentCount = balances.Sum(item => item.UnknownAssignmentCount),
            LegacyPaymentAmount = balances.Sum(item => item.LegacyPaymentAmount),
            UnallocatedCredit = balances.Sum(item => item.UnallocatedCredit),
            Branches = branchTotals.OrderBy(item => item.Key)
                .Select(item => new BranchOutstandingAmountDto { BranchId = item.Key, OutstandingAmount = item.Value })
                .ToList()
        };
    }, System.Data.IsolationLevel.RepeatableRead);
    return result ?? throw new InvalidOperationException("The branch outstanding report did not complete.");
}



}