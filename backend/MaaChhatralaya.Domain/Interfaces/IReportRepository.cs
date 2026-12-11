using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IReportRepository
{
    Task<List<Student>>
        GetStudentsForReportAsync(
            long tenantId);

    Task<int>
        GetTotalBedsAsync(
            long tenantId);

    Task<int>
        GetOccupiedBedsAsync(
            long tenantId);

    Task<decimal>
        GetTotalFeeCollectedAsync(
            long tenantId);

    Task<int>
        GetFeeTransactionCountAsync(
            long tenantId);


Task<int>
    GetTotalComplaintsAsync(
        long tenantId);

Task<int>
    GetOpenComplaintsAsync(
        long tenantId);

Task<int>
    GetResolvedComplaintsAsync(
        long tenantId);

Task<int> GetTotalStudentsAsync(
    long tenantId);

Task<int> GetPresentTodayAsync(
    long tenantId);

}