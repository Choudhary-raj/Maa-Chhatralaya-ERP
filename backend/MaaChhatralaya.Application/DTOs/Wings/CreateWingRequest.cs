namespace MaaChhatralaya.Application.DTOs.Wings;

public sealed class CreateWingRequest
{
    public long BranchId { get; set; }

    public string WingName { get; set; } = string.Empty;

    public string? WingCode { get; set; }
}
