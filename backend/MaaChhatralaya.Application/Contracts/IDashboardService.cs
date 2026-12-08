using MaaChhatralaya.Application.DTOs.Dashboard;

namespace MaaChhatralaya.Application.Contracts;

public interface IDashboardService
{
    Task<DashboardSummaryDto>
        GetSummaryAsync();

        Task<OutstandingFeeDashboardDto>
    GetOutstandingFeeDashboardAsync();
}