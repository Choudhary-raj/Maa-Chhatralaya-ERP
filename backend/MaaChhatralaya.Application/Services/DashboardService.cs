using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs;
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
        return new DashboardSummaryDto
        {
            TotalStudents =
                await _repository
                    .GetTotalStudentsAsync(),

            OccupiedBeds =
                await _repository
                    .GetOccupiedBedsAsync(),

            VacantBeds =
                await _repository
                    .GetVacantBedsAsync(),

            TotalCollection =
                await _repository
                    .GetTotalCollectionAsync()
        };
    }
}