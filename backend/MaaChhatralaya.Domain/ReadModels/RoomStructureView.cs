using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.ReadModels;

public sealed record RoomStructureView(
    Room Room,
    string? FloorName,
    long? WingId,
    string? WingName);
