namespace MaaChhatralaya.Application.DTOs.Floors;

/// <summary>Changes number and/or name; the branch and wing of a floor never change.</summary>
public sealed class UpdateFloorRequest
{
    public int? FloorNumber { get; set; }

    public string FloorName { get; set; } = string.Empty;
}
