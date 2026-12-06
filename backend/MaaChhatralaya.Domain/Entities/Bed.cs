namespace MaaChhatralaya.Domain.Entities;

public class Bed
{
    public long BedId { get; set; }

    public long TenantId { get; set; }

    public long RoomId { get; set; }

    public string BedNumber { get; set; }
        = string.Empty;

    public bool IsOccupied { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}