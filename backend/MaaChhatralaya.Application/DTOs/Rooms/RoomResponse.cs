namespace MaaChhatralaya.Application.DTOs.Rooms;

public sealed class RoomResponse
{
    public long RoomId { get; set; }

    public long TenantId { get; set; }

    public long BranchId { get; set; }

    public string RoomNumber { get; set; }
        = string.Empty;

    public int Capacity { get; set; }

    public bool IsActive { get; set; }
}