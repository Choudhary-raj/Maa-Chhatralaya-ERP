using MaaChhatralaya.Application.DTOs.Reports;

namespace MaaChhatralaya.Application.Contracts;

public interface IReportService
{
    Task<List<StudentReportDto>>
        GetStudentReportAsync();

    Task<OccupancyReportDto>
        GetOccupancyReportAsync();

    Task<FeeCollectionReportDto>
        GetFeeCollectionReportAsync();

    Task<ComplaintSummaryReportDto>
        GetComplaintSummaryReportAsync();
    
    Task<AttendanceReportDto>
        GetAttendanceReportAsync();

    Task<List<FeeDefaulterReportDto>>
        GetFeeDefaultersReportAsync();

    Task<BranchOutstandingReportDto> GetBranchOutstandingAsync();

}