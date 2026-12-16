namespace MaaChhatralaya.Domain.Entities;

public class Floor
{
    public long FloorId { get; set; }

    public long TenantId { get; set; }

    public long BranchId { get; set; }

    public long? WingId { get; set; }

    public int FloorNumber { get; set; }

    public string FloorName { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}
