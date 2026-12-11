namespace MaaChhatralaya.Application.DTOs.Recovery;

public sealed class UpdateRecoveryStatusRequest
{
    public string Status { get; set; }
        = string.Empty;

    public string Notes { get; set; }
        = string.Empty;

    public DateTime? PromiseToPayDate { get; set; }
}