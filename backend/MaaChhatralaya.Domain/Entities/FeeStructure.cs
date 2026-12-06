namespace MaaChhatralaya.Domain.Entities;

public class FeeStructure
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