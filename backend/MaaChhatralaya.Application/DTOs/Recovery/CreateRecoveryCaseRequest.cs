namespace MaaChhatralaya.Application.DTOs.Recovery;

public sealed class CreateRecoveryCaseRequest
{
    public long StudentId { get; set; }

    public decimal PendingAmount { get; set; }

    public string Notes { get; set; }
        = string.Empty;
}