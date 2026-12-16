using MaaChhatralaya.Domain.ReadModels;

namespace MaaChhatralaya.Application.DTOs.Rooms;

public sealed class RoomResponse
{
    public long RoomId { get; set; }

    public long TenantId { get; set; }

    public long BranchId { get; set; }

    public long? FloorId { get; set; }

    public string? FloorName { get; set; }

    public long? WingId { get; set; }

    public string? WingName { get; set; }

    public string RoomNumber { get; set; }
        = string.Empty;

    public int Capacity { get; set; }

    public bool IsActive { get; set; }

    public static RoomResponse From(RoomStructureView view) =>
        new()
        {
            RoomId = view.Room.RoomId,
            TenantId = view.Room.TenantId,
            BranchId = view.Room.BranchId,
            FloorId = view.Room.FloorId,
            FloorName = view.FloorName,
            WingId = view.WingId,
            WingName = view.WingName,
            RoomNumber = view.Room.RoomNumber,
            Capacity = view.Room.Capacity,
            IsActive = view.Room.IsActive
        };
}