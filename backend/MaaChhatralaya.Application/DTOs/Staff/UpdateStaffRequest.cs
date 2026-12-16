using System.ComponentModel.DataAnnotations;

namespace MaaChhatralaya.Application.DTOs.Staff;

public sealed class UpdateStaffRequest
{
    [Required]
    [StringLength(200)]
    public string FullName { get; set; } = string.Empty;

    public long? BranchId { get; set; }
}
