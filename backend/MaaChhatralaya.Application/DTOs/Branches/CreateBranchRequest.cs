using System.ComponentModel.DataAnnotations;

namespace MaaChhatralaya.Application.DTOs.Branches;

public sealed class CreateBranchRequest
{
    [Required]
    [Range(1, long.MaxValue)]
    public long? HostelId { get; set; }

    public string BranchCode { get; set; } = string.Empty;

    public string BranchName { get; set; } = string.Empty;
}