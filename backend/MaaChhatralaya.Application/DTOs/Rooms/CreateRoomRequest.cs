namespace MaaChhatralaya.Application.DTOs.Rooms;

public sealed class CreateRoomRequest
{
    public long BranchId { get; set; }

    public string RoomNumber { get; set; }
        = string.Empty;

    public int Capacity { get; set; }
}