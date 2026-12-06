namespace MaaChhatralaya.Application.DTOs.Beds;

public sealed class BedResponse
{
    public long BedId { get; set; }

    public long TenantId { get; set; }

    public long RoomId { get; set; }

    public string BedNumber { get; set; }
        = string.Empty;

    public bool IsOccupied { get; set; }

    public bool IsActive { get; set; }
}