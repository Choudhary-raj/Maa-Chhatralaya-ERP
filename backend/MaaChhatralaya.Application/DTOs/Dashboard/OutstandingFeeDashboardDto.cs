namespace MaaChhatralaya.Application.DTOs.Dashboard;

public sealed class OutstandingFeeDashboardDto
{
    public decimal TotalAssignedAmount { get; set; }

    public decimal TotalCollectedAmount { get; set; }

    public decimal TotalOutstandingAmount { get; set; }

    public int TotalDefaulters { get; set; }

    public decimal RecoveryPercentage { get; set; }

    public decimal AllocatedAmount { get; set; }
    public decimal UnknownLegacyAmount { get; set; }
    public int UnknownAssignmentCount { get; set; }
    public decimal UnallocatedCredit { get; set; }
    public decimal LegacyPaymentAmount { get; set; }
}