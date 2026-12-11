namespace MaaChhatralaya.Domain.Entities;

public sealed class TenantSubscription
{
    public long TenantId { get; set; }

    public long? SubscriptionPlanId { get; set; }

    public SubscriptionPlan? Plan { get; set; }

    public string Status { get; set; } = "Unassigned";

    public DateTime? TrialStartedAtUtc { get; set; }

    public DateTime? TrialEndsAtUtc { get; set; }

    public int? TrialDurationDays { get; set; }

    public long? TrialExtendedByUserId { get; set; }

    public DateTime? TrialExtendedAtUtc { get; set; }

    public string? TrialExtensionReason { get; set; }

    public long? ChangedByUserId { get; set; }

    public DateTime? ChangedAtUtc { get; set; }

    public string? PreviousStatus { get; set; }

    public string NewStatus { get; set; } = "Unassigned";

    public long? PreviousPlanId { get; set; }

    public long? NewPlanId { get; set; }

    public string? ChangeReason { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
