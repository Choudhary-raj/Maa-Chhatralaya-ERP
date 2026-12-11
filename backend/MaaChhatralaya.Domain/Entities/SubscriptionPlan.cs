namespace MaaChhatralaya.Domain.Entities;

public sealed class SubscriptionPlan
{
    public long SubscriptionPlanId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal? MonthlyPrice { get; set; }

    public decimal? AnnualPrice { get; set; }

    public string Currency { get; set; } = "INR";

    public int? MaxActiveUsers { get; set; }

    public int? MaxStudents { get; set; }

    public int? MaxBranches { get; set; }

    public int? MaxHostels { get; set; }

    public int? MaxActiveBeds { get; set; }

    public bool IsCustomPricing { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }
}
