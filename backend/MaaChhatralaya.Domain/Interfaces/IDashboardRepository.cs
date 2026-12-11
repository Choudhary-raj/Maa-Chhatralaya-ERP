namespace MaaChhatralaya.Domain.Interfaces;

public interface IDashboardRepository
{
    Task<int> GetTotalStudentsAsync(
        long tenantId);

    Task<int> GetOccupiedBedsAsync(
        long tenantId);

    Task<int> GetVacantBedsAsync(
        long tenantId);

    Task<decimal> GetTotalCollectionAsync(
        long tenantId);

    Task<int> GetTotalBedsAsync(
        long tenantId);

    Task<int> GetOpenComplaintsAsync(
        long tenantId);

    Task<int> GetVisitorsInsideCampusAsync(
        long tenantId);

    Task<int> GetTransactionCountAsync(
        long tenantId);

    Task<int> GetTotalComplaintsAsync(
        long tenantId);

    Task<int> GetPresentTodayCountAsync(
        long tenantId);

    Task<int> GetTotalStudentsForAttendanceAsync(
        long tenantId);

Task<decimal>
    GetTotalAssignedAmountAsync(
        long tenantId);

Task<decimal>
    GetTotalCollectedAmountAsync(
        long tenantId);

Task<int>
    GetTotalDefaultersAsync(
        long tenantId);


}