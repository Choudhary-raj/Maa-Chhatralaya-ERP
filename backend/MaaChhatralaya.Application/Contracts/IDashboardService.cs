using MaaChhatralaya.Application.DTOs;

namespace MaaChhatralaya.Application.Contracts;

public interface IDashboardService
{
    Task<DashboardSummaryDto>
        GetSummaryAsync();
}