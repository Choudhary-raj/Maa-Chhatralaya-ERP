namespace MaaChhatralaya.Application.DTOs.Subscriptions;

public sealed class SubscriptionUsageResponse
{
    public long TenantId { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? PlanName { get; set; }

    public bool QuotaEnforced { get; set; }

    public int ActiveUsers { get; set; }

    public int Students { get; set; }

    public int Branches { get; set; }

    public int Hostels { get; set; }

    public int ActiveBeds { get; set; }

    public int? RemainingActiveUsers { get; set; }

    public int? RemainingStudents { get; set; }

    public int? RemainingBranches { get; set; }

    public int? RemainingHostels { get; set; }

    public int? RemainingActiveBeds { get; set; }
}
