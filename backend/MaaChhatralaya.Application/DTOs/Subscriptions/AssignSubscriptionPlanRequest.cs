namespace MaaChhatralaya.Application.DTOs.Subscriptions;

public sealed class AssignSubscriptionPlanRequest
{
    public long PlanId { get; set; }

    public string Reason { get; set; } = string.Empty;
}
