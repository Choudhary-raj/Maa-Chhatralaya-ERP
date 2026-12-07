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

}