namespace MaaChhatralaya.Application.DTOs.Beds;

public sealed class CreateBedRequest
{
    public long RoomId { get; set; }

    public string BedNumber { get; set; }
        = string.Empty;
}