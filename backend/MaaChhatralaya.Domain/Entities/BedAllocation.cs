namespace MaaChhatralaya.Domain.Entities;

public class BedAllocation
{
    public long AllocationId { get; set; }

    public long TenantId { get; set; }

    public long StudentId { get; set; }

    public long BedId { get; set; }

    public DateTime AllocatedDate { get; set; }

    public DateTime? ReleasedDate { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}