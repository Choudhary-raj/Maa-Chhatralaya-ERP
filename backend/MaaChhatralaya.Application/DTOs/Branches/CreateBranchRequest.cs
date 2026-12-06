namespace MaaChhatralaya.Application.DTOs.Branches;

public sealed class CreateBranchRequest
{
    public string BranchCode { get; set; } = string.Empty;

    public string BranchName { get; set; } = string.Empty;
}