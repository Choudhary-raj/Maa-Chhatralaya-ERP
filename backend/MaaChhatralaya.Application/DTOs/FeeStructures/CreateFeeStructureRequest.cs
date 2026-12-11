namespace MaaChhatralaya.Application.DTOs.FeeStructures;

public sealed class CreateFeeStructureRequest
{
    public string Name { get; set; }
        = string.Empty;

    public decimal HostelFee { get; set; }

    public decimal MessFee { get; set; }

    public decimal SecurityFee { get; set; }
}