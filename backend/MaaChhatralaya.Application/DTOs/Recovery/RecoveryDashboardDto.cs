namespace MaaChhatralaya.Application.DTOs.Recovery;

public sealed class RecoveryDashboardDto
{
    public int TotalCases { get; set; }

    public int PendingCases { get; set; }

    public int ContactedCases { get; set; }

    public int PromiseToPayCases { get; set; }

    public int RecoveredCases { get; set; }

    public decimal RecoverySuccessRate { get; set; }
}