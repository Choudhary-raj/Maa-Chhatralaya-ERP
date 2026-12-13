namespace MaaChhatralaya.Application.DTOs.Staff;

public sealed class CreateStaffResponse
{
    public long StaffId { get; set; }

    public string EmployeeCode { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public long TenantId { get; set; }
}
