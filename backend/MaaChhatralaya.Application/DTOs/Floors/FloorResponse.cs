using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.DTOs.Floors;

public sealed class FloorResponse
{
    public long FloorId { get; set; }

    public long TenantId { get; set; }

    public long BranchId { get; set; }

    public long? WingId { get; set; }

    public int FloorNumber { get; set; }

    public string FloorName { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public static FloorResponse From(Floor floor) => new()
    {
        FloorId = floor.FloorId,
        TenantId = floor.TenantId,
        BranchId = floor.BranchId,
        WingId = floor.WingId,
        FloorNumber = floor.FloorNumber,
        FloorName = floor.FloorName,
        IsActive = floor.IsActive,
        CreatedAt = floor.CreatedAt
    };
}
