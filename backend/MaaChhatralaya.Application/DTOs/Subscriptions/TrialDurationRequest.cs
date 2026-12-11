namespace MaaChhatralaya.Application.DTOs.Subscriptions;

public sealed class TrialDurationRequest
{
    public int DurationDays { get; set; }

    public string Reason { get; set; } = string.Empty;
}
