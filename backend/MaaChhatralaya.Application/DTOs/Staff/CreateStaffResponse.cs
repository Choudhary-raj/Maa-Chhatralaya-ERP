namespace MaaChhatralaya.Application.DTOs.Staff;

public sealed class CreateStaffResponse
{
    public long StaffId { get; set; }

    public string EmployeeCode { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public long TenantId { get; set; }

    public long? BranchId { get; set; }

    public string? BranchCode { get; set; }

    public string? BranchName { get; set; }
}
