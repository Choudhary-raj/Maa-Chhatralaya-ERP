namespace MaaChhatralaya.Application.DTOs.Subscriptions;

public sealed class SubscriptionLimitsResponse
{
    public long TenantId { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? PlanName { get; set; }

    public bool QuotaEnforced { get; set; }

    public int? MaxActiveUsers { get; set; }

    public int? MaxStudents { get; set; }

    public int? MaxBranches { get; set; }

    public int? MaxHostels { get; set; }

    public int? MaxActiveBeds { get; set; }
}
