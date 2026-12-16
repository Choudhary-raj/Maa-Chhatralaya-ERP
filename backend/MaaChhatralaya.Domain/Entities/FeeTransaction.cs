using MaaChhatralaya.Domain.Common;

namespace MaaChhatralaya.Domain.Entities;

public class FeeTransaction : BaseEntity
{
    public long Id { get; set; }

    public long TenantId { get; set; }

    public long StudentId { get; set; }

    public decimal Amount { get; set; }

    public int? AllocationVersion { get; set; }

    public DateTime PaymentDate { get; set; }

    public string PaymentMode { get; set; }
        = string.Empty;

    public string Remarks { get; set; }
        = string.Empty;
}
