namespace MaaChhatralaya.Application.DTOs.Students;

public sealed class StudentTransferResponse
{
    public string StudentCode { get; set; } = string.Empty;

    public long OldBranchId { get; set; }

    public long OldRoomId { get; set; }

    public long OldBedId { get; set; }

    public long NewBranchId { get; set; }

    public long NewRoomId { get; set; }

    public long NewBedId { get; set; }
}
