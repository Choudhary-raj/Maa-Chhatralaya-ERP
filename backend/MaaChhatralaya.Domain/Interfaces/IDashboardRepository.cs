namespace MaaChhatralaya.Domain.Interfaces;

public interface IDashboardRepository
{
    Task<int> GetTotalStudentsAsync();

    Task<int> GetOccupiedBedsAsync();

    Task<int> GetVacantBedsAsync();

    Task<decimal> GetTotalCollectionAsync();

Task<int> GetTotalBedsAsync();

Task<int> GetOpenComplaintsAsync();

Task<int> GetVisitorsInsideCampusAsync();

Task<int> GetTransactionCountAsync();

Task<int> GetTotalComplaintsAsync();

Task<int> GetPresentTodayCountAsync();

Task<int> GetTotalStudentsForAttendanceAsync();

Task<decimal>
    GetTotalAssignedAmountAsync();

Task<decimal>
    GetTotalCollectedAmountAsync();

Task<int>
    GetTotalDefaultersAsync();


}