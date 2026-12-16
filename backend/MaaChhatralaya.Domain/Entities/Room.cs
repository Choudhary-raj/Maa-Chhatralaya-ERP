namespace MaaChhatralaya.Domain.Entities;

public class Room
{
    public long RoomId { get; set; }

    public long TenantId { get; set; }

    public long BranchId { get; set; }

    public long? FloorId { get; set; }

    public string RoomNumber { get; set; }
        = string.Empty;

    public int Capacity { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}