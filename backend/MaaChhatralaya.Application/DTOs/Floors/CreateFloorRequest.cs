namespace MaaChhatralaya.Application.DTOs.Floors;

public sealed class CreateFloorRequest
{
    public long BranchId { get; set; }

    /// <summary>Optional: a floor may belong directly to the branch.</summary>
    public long? WingId { get; set; }

    public int? FloorNumber { get; set; }

    public string FloorName { get; set; } = string.Empty;
}
