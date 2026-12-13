namespace MaaChhatralaya.Application.DTOs.Students;

public sealed class StudentAllocationHistoryResponse
{
    public string StudentCode { get; set; } = string.Empty;

    public List<StudentAllocationHistoryEntry> Allocations { get; set; } = new();
}

public sealed class StudentAllocationHistoryEntry
{
    public long AllocationId { get; set; }

    public long BedId { get; set; }

    public string? BedNumber { get; set; }

    public long? RoomId { get; set; }

    public string? RoomNumber { get; set; }

    public long? BranchId { get; set; }

    public string? BranchName { get; set; }

    public DateTime AllocatedDate { get; set; }

    public DateTime? ReleasedDate { get; set; }

    public bool IsActive { get; set; }
}
