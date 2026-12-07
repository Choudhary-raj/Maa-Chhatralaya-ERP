namespace MaaChhatralaya.Application.DTOs.Rooms;

public sealed class UpdateRoomRequest
{
    public string RoomNumber { get; set; }
        = string.Empty;

    public int Capacity { get; set; }
}