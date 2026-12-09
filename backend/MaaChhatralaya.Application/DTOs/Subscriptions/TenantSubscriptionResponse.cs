namespace MaaChhatralaya.Application.DTOs.Subscriptions;

public sealed class TenantSubscriptionResponse
{
    public long TenantId { get; set; }

    public string Status { get; set; } = string.Empty;

    public SubscriptionPlanResponse? Plan { get; set; }

    public DateTime? TrialStartedAtUtc { get; set; }

    public DateTime? TrialEndsAtUtc { get; set; }

    public int? TrialDurationDays { get; set; }

    public long? TrialExtendedByUserId { get; set; }

    public DateTime? TrialExtendedAtUtc { get; set; }

    public string? TrialExtensionReason { get; set; }

    public long? ChangedByUserId { get; set; }

    public DateTime? ChangedAtUtc { get; set; }

    public string? PreviousStatus { get; set; }

    public string NewStatus { get; set; } = string.Empty;

    public long? PreviousPlanId { get; set; }

    public long? NewPlanId { get; set; }

    public string? ChangeReason { get; set; }
}
