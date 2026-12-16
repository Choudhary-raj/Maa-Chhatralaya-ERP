namespace MaaChhatralaya.Application.DTOs.Wings;

public sealed class UpdateWingRequest
{
    public string WingName { get; set; } = string.Empty;

    public string? WingCode { get; set; }
}
