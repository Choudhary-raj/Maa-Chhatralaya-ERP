namespace MaaChhatralaya.Application.DTOs.Dashboard;

public sealed class OutstandingFeeDashboardDto
{
    public decimal TotalAssignedAmount { get; set; }

    public decimal TotalCollectedAmount { get; set; }

    public decimal TotalOutstandingAmount { get; set; }

    public int TotalDefaulters { get; set; }

    public decimal RecoveryPercentage { get; set; }
}