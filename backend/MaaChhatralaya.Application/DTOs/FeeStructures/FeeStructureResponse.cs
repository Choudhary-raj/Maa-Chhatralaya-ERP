namespace MaaChhatralaya.Application.DTOs.FeeStructures;

public sealed class FeeStructureResponse
{
    public long Id { get; set; }

    public long TenantId { get; set; }

    public string Name { get; set; }
        = string.Empty;

    public decimal HostelFee { get; set; }

    public decimal MessFee { get; set; }

    public decimal SecurityFee { get; set; }

    public bool IsActive { get; set; }
}