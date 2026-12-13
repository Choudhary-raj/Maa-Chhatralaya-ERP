namespace MaaChhatralaya.Domain.Entities;

public class Student
{
    public long StudentId { get; set; }

    public long TenantId { get; set; }

    public string StudentCode { get; set; } = string.Empty;

    public long BranchId { get; set; }

    public long RoomId { get; set; }

    public long BedId { get; set; }

    public string FullName { get; set; }
        = string.Empty;

    public string MobileNumber { get; set; }
        = string.Empty;

    public string Email { get; set; }
        = string.Empty;

    public string Address { get; set; }
        = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}